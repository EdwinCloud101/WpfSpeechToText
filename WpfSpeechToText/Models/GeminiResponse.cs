namespace WpfSpeechToText.Models;

public class GeminiResponse
{
    public string Action { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public Car? Car { get; set; }
    public string? Vin { get; set; }
}
