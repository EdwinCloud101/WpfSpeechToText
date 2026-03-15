using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WpfSpeechToText.Models;
using WpfSpeechToText.Services;

namespace WpfSpeechToText.ViewModels;

public partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly IAudioRecorderService _audioRecorder;
    private readonly ITranscriptionService _transcriptionService;
    private readonly IGeminiService _geminiService;
    private readonly IInventoryService _inventoryService;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CopyToClipboardCommand))]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
    private string _transcribedText = string.Empty;

    [ObservableProperty]
    private string _aiResponseText = "What can I help you with?";

    [ObservableProperty]
    private bool _isRecording;

    [ObservableProperty]
    private bool _isProcessing;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private float _audioLevel;

    public ObservableCollection<Car> Cars => _inventoryService.Cars;

    public MainViewModel(
        IAudioRecorderService audioRecorder,
        ITranscriptionService transcriptionService,
        IGeminiService geminiService,
        IInventoryService inventoryService)
    {
        _audioRecorder = audioRecorder;
        _transcriptionService = transcriptionService;
        _geminiService = geminiService;
        _inventoryService = inventoryService;
        _audioRecorder.AudioLevelChanged += OnAudioLevelChanged;
    }

    [RelayCommand]
    private void ToggleRecording()
    {
        if (IsRecording)
        {
            AcceptRecordingCommand.Execute(null);
        }
        else
        {
            StartRecording();
        }
    }

    private void StartRecording()
    {
        try
        {
            ErrorMessage = null;
            _audioRecorder.StartRecording();
            IsRecording = true;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Microphone access failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private void CancelRecording()
    {
        if (!IsRecording) return;

        try
        {
            _audioRecorder.StopRecording();
        }
        catch { }

        IsRecording = false;
        AudioLevel = 0;
        ErrorMessage = null;
    }

    [RelayCommand]
    private async Task AcceptRecordingAsync()
    {
        if (!IsRecording) return;

        byte[] audioData;
        try
        {
            audioData = _audioRecorder.StopRecording();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to stop recording: {ex.Message}";
            IsRecording = false;
            return;
        }

        IsRecording = false;
        AudioLevel = 0;
        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            var text = await _transcriptionService.TranscribeAsync(audioData, "recording.wav");
            TranscribedText = text;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Transcription failed: {ex.Message}";
        }
        finally
        {
            IsProcessing = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private async Task SubmitAsync()
    {
        if (string.IsNullOrWhiteSpace(TranscribedText)) return;

        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            var response = await _geminiService.ProcessCommandAsync(TranscribedText, _inventoryService.Cars.ToList());
            AiResponseText = response.Message;
            ApplyAction(response);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Processing failed: {ex.Message}";
        }
        finally
        {
            IsProcessing = false;
        }
    }

    private bool CanSubmit() => !string.IsNullOrWhiteSpace(TranscribedText);

    [RelayCommand]
    private void RefreshInventory()
    {
        _inventoryService.Load();
    }

    private void ApplyAction(GeminiResponse response)
    {
        switch (response.Action.ToLowerInvariant())
        {
            case "add" when response.Car != null:
                _inventoryService.Add(response.Car);
                break;

            case "remove" when !string.IsNullOrEmpty(response.Vin):
                _inventoryService.Remove(response.Vin);
                break;

            case "update" when !string.IsNullOrEmpty(response.Vin) && response.Car != null:
                _inventoryService.Update(response.Vin, response.Car);
                break;

            case "query":
                break;
        }
    }

    [RelayCommand(CanExecute = nameof(CanCopyToClipboard))]
    private void CopyToClipboard()
    {
        if (!string.IsNullOrWhiteSpace(TranscribedText))
        {
            Clipboard.SetText(TranscribedText);
        }
    }

    private bool CanCopyToClipboard() => !string.IsNullOrWhiteSpace(TranscribedText);

    [RelayCommand]
    private void ClearText()
    {
        TranscribedText = string.Empty;
        AiResponseText = "What can I help you with?";
        ErrorMessage = null;
    }

    private void OnAudioLevelChanged(object? sender, float level)
    {
        AudioLevel = level;
    }

    public void Dispose()
    {
        _audioRecorder.AudioLevelChanged -= OnAudioLevelChanged;
        _audioRecorder.Dispose();
        if (_transcriptionService is IDisposable disposable)
            disposable.Dispose();
    }
}
