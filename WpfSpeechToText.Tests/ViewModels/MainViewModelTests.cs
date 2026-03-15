using Moq;
using WpfSpeechToText.Models;
using WpfSpeechToText.Services;
using WpfSpeechToText.ViewModels;
using Xunit;

namespace WpfSpeechToText.Tests.ViewModels;

public class MainViewModelTests
{
    private readonly Mock<IAudioRecorderService> _mockRecorder;
    private readonly Mock<ITranscriptionService> _mockTranscription;
    private readonly Mock<IGeminiService> _mockGemini;
    private readonly Mock<IInventoryService> _mockInventory;
    private readonly MainViewModel _viewModel;

    public MainViewModelTests()
    {
        _mockRecorder = new Mock<IAudioRecorderService>();
        _mockTranscription = new Mock<ITranscriptionService>();
        _mockGemini = new Mock<IGeminiService>();
        _mockInventory = new Mock<IInventoryService>();
        _mockInventory.Setup(i => i.Cars).Returns(new System.Collections.ObjectModel.ObservableCollection<Car>());

        _viewModel = new MainViewModel(
            _mockRecorder.Object,
            _mockTranscription.Object,
            _mockGemini.Object,
            _mockInventory.Object);
    }

    [Fact]
    public void InitialState_IsIdle()
    {
        Assert.False(_viewModel.IsRecording);
        Assert.False(_viewModel.IsProcessing);
        Assert.Equal(string.Empty, _viewModel.TranscribedText);
        Assert.Equal("What can I help you with?", _viewModel.AiResponseText);
        Assert.Null(_viewModel.ErrorMessage);
    }

    [Fact]
    public void ToggleRecording_StartsRecording_WhenNotRecording()
    {
        _viewModel.ToggleRecordingCommand.Execute(null);

        _mockRecorder.Verify(r => r.StartRecording(), Times.Once);
        Assert.True(_viewModel.IsRecording);
    }

    [Fact]
    public void ToggleRecording_SetsErrorMessage_WhenMicAccessFails()
    {
        _mockRecorder.Setup(r => r.StartRecording())
            .Throws(new InvalidOperationException("No microphone found"));

        _viewModel.ToggleRecordingCommand.Execute(null);

        Assert.False(_viewModel.IsRecording);
        Assert.Contains("Microphone access failed", _viewModel.ErrorMessage);
    }

    [Fact]
    public void CancelRecording_StopsRecordingWithoutProcessing()
    {
        _mockRecorder.Setup(r => r.StopRecording()).Returns(new byte[100]);

        _viewModel.ToggleRecordingCommand.Execute(null);
        Assert.True(_viewModel.IsRecording);

        _viewModel.CancelRecordingCommand.Execute(null);

        Assert.False(_viewModel.IsRecording);
        Assert.False(_viewModel.IsProcessing);
        _mockTranscription.Verify(t => t.TranscribeAsync(It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AcceptRecording_OnlyTranscribes_DoesNotCallGemini()
    {
        var audioData = new byte[] { 1, 2, 3 };
        _mockRecorder.Setup(r => r.StopRecording()).Returns(audioData);
        _mockTranscription.Setup(t => t.TranscribeAsync(audioData, "recording.wav", It.IsAny<CancellationToken>()))
            .ReturnsAsync("Add a red car");

        _viewModel.ToggleRecordingCommand.Execute(null);
        await _viewModel.AcceptRecordingCommand.ExecuteAsync(null);

        Assert.Equal("Add a red car", _viewModel.TranscribedText);
        Assert.False(_viewModel.IsProcessing);
        _mockGemini.Verify(g => g.ProcessCommandAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Car>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Submit_SendsToGemini_AddAction()
    {
        var newCar = new Car { Vin = "VIN-NEW123", Make = "Toyota", Model = "Camry", Year = 2024, Color = "Red", Price = 30000, Mileage = 0 };
        var geminiResponse = new GeminiResponse { Action = "add", Message = "Added a red Toyota Camry!", Car = newCar };

        _mockGemini.Setup(g => g.ProcessCommandAsync("Add a red 2024 Toyota Camry", It.IsAny<IReadOnlyList<Car>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(geminiResponse);

        _viewModel.TranscribedText = "Add a red 2024 Toyota Camry";
        await _viewModel.SubmitCommand.ExecuteAsync(null);

        Assert.Equal("Added a red Toyota Camry!", _viewModel.AiResponseText);
        _mockInventory.Verify(i => i.Add(newCar), Times.Once);
        Assert.False(_viewModel.IsProcessing);
    }

    [Fact]
    public async Task Submit_SendsToGemini_RemoveAction()
    {
        var geminiResponse = new GeminiResponse { Action = "remove", Message = "Removed the blue Honda.", Vin = "VIN-DEF67890" };

        _mockGemini.Setup(g => g.ProcessCommandAsync("Remove the blue Honda", It.IsAny<IReadOnlyList<Car>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(geminiResponse);

        _viewModel.TranscribedText = "Remove the blue Honda";
        await _viewModel.SubmitCommand.ExecuteAsync(null);

        _mockInventory.Verify(i => i.Remove("VIN-DEF67890"), Times.Once);
        Assert.Equal("Removed the blue Honda.", _viewModel.AiResponseText);
    }

    [Fact]
    public async Task Submit_SendsToGemini_UpdateAction()
    {
        var updatedCar = new Car { Vin = "VIN-ABC12345", Make = "Toyota", Model = "Camry", Year = 2023, Color = "White", Price = 25000, Mileage = 15000 };
        var geminiResponse = new GeminiResponse { Action = "update", Message = "Updated price.", Vin = "VIN-ABC12345", Car = updatedCar };

        _mockGemini.Setup(g => g.ProcessCommandAsync("Change the Camry price to 25000", It.IsAny<IReadOnlyList<Car>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(geminiResponse);

        _viewModel.TranscribedText = "Change the Camry price to 25000";
        await _viewModel.SubmitCommand.ExecuteAsync(null);

        _mockInventory.Verify(i => i.Update("VIN-ABC12345", updatedCar), Times.Once);
    }

    [Fact]
    public async Task Submit_SendsToGemini_QueryAction_NoMutation()
    {
        var geminiResponse = new GeminiResponse { Action = "query", Message = "You have 5 cars in inventory." };

        _mockGemini.Setup(g => g.ProcessCommandAsync("How many cars do we have?", It.IsAny<IReadOnlyList<Car>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(geminiResponse);

        _viewModel.TranscribedText = "How many cars do we have?";
        await _viewModel.SubmitCommand.ExecuteAsync(null);

        Assert.Equal("You have 5 cars in inventory.", _viewModel.AiResponseText);
        _mockInventory.Verify(i => i.Add(It.IsAny<Car>()), Times.Never);
        _mockInventory.Verify(i => i.Remove(It.IsAny<string>()), Times.Never);
        _mockInventory.Verify(i => i.Update(It.IsAny<string>(), It.IsAny<Car>()), Times.Never);
    }

    [Fact]
    public async Task Submit_SetsErrorMessage_WhenGeminiFails()
    {
        _mockGemini.Setup(g => g.ProcessCommandAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Car>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("API key not set"));

        _viewModel.TranscribedText = "add a car";
        await _viewModel.SubmitCommand.ExecuteAsync(null);

        Assert.Contains("Processing failed", _viewModel.ErrorMessage);
        Assert.False(_viewModel.IsProcessing);
    }

    [Fact]
    public async Task AcceptRecording_SetsErrorMessage_WhenTranscriptionFails()
    {
        _mockRecorder.Setup(r => r.StopRecording()).Returns(new byte[] { 1, 2, 3 });
        _mockTranscription.Setup(t => t.TranscribeAsync(It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("API key not set"));

        _viewModel.ToggleRecordingCommand.Execute(null);
        await _viewModel.AcceptRecordingCommand.ExecuteAsync(null);

        Assert.Contains("Transcription failed", _viewModel.ErrorMessage);
        Assert.False(_viewModel.IsProcessing);
    }

    [Fact]
    public async Task Submit_ReplacesAiResponse()
    {
        var geminiResponse = new GeminiResponse { Action = "query", Message = "Second response" };

        _mockGemini.Setup(g => g.ProcessCommandAsync("Second command", It.IsAny<IReadOnlyList<Car>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(geminiResponse);

        _viewModel.AiResponseText = "First response";
        _viewModel.TranscribedText = "Second command";
        await _viewModel.SubmitCommand.ExecuteAsync(null);

        Assert.Equal("Second response", _viewModel.AiResponseText);
    }

    [Fact]
    public void ClearText_ClearsTextAndResetsAiResponse()
    {
        _viewModel.TranscribedText = "Some text";
        _viewModel.AiResponseText = "Some response";
        _viewModel.ErrorMessage = "Some error";

        _viewModel.ClearTextCommand.Execute(null);

        Assert.Equal(string.Empty, _viewModel.TranscribedText);
        Assert.Equal("What can I help you with?", _viewModel.AiResponseText);
        Assert.Null(_viewModel.ErrorMessage);
    }

    [Fact]
    public void CancelRecording_DoesNothing_WhenNotRecording()
    {
        _viewModel.CancelRecordingCommand.Execute(null);

        Assert.False(_viewModel.IsRecording);
        _mockRecorder.Verify(r => r.StopRecording(), Times.Never);
    }

    [Fact]
    public async Task AcceptRecording_DoesNothing_WhenNotRecording()
    {
        await _viewModel.AcceptRecordingCommand.ExecuteAsync(null);

        _mockRecorder.Verify(r => r.StopRecording(), Times.Never);
        _mockTranscription.Verify(t => t.TranscribeAsync(It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void AudioLevelChanged_UpdatesAudioLevel()
    {
        _mockRecorder.Raise(r => r.AudioLevelChanged += null, _mockRecorder.Object, 0.75f);

        Assert.Equal(0.75f, _viewModel.AudioLevel);
    }

    [Fact]
    public void Dispose_UnsubscribesFromEvents()
    {
        _viewModel.Dispose();

        _mockRecorder.Raise(r => r.AudioLevelChanged += null, _mockRecorder.Object, 0.5f);
        _mockRecorder.Verify(r => r.Dispose(), Times.Once);
    }

    [Fact]
    public void RefreshInventory_CallsLoad()
    {
        _viewModel.RefreshInventoryCommand.Execute(null);

        _mockInventory.Verify(i => i.Load(), Times.Once);
    }
}
