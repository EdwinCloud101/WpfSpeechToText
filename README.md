# WPF Speech-to-Text with Agentic AI

A WPF desktop application that demonstrates infusing AI into traditional desktop software. Users speak voice commands that are transcribed and interpreted by an AI agent to perform real actions — not chat, but agentic integration.

The example use case is a **car dealership inventory manager**: speak naturally to add, remove, update, or query cars in inventory.

## How It Works

```
Voice Command → OpenAI Whisper (speech-to-text) → Google Gemini (intent + action) → Application executes
```

1. **Speak** a command into the microphone (or type it)
2. **Whisper API** transcribes the audio to text
3. **Google Gemini 2.5 Flash Lite** interprets the intent, resolves references ("the blue Honda"), and returns a structured action
4. The application **executes the action** — adding, removing, or updating inventory records

## Screenshots

*(Coming soon)*

## Tech Stack

| Component | Technology |
|---|---|
| Framework | WPF (.NET 10) |
| Speech-to-Text | OpenAI Whisper API |
| AI Agent | Google Gemini 2.5 Flash Lite |
| Architecture | MVVM (CommunityToolkit.Mvvm) |
| DI | Microsoft.Extensions.DependencyInjection |
| Audio | NAudio |
| Tests | xUnit + Moq |

## Cost

| Service | Cost |
|---|---|
| OpenAI Whisper | ~$0.006 / minute of audio |
| Gemini 2.5 Flash Lite | Fractions of a cent per request |

## Setup

### Prerequisites

- .NET 10 SDK (Preview)
- A microphone

### API Keys

Set two environment variables:

```
OPENAI_WHISPER=your-openai-api-key
GEMINI_API_KEY=your-google-gemini-api-key
```

### Run

```bash
cd WpfSpeechToText
dotnet run
```

### Test

```bash
cd WpfSpeechToText.Tests
dotnet test
```

## Project Structure

```
WpfSpeechToText/
├── Models/            Car, GeminiResponse
├── Services/          Whisper, Gemini, Inventory (JSON persistence)
├── ViewModels/        MainViewModel (MVVM)
├── Controls/          Audio visualizer
├── Converters/        WPF value converters
└── MainWindow.xaml    Two-tab layout (Main + Car Dealership)
```

## Voice Command Examples

- "Add a 2024 red Toyota Camry priced at thirty thousand"
- "Remove the blue Honda Civic"
- "Change the price of the BMW X5 to fifty-five thousand"
- "How many cars do we have in inventory?"
- "What's the most expensive car?"

## License

MIT
