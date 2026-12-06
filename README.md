## Interactive Museum

An interactive bilingual museum kiosk exploring the history and properties of aluminium in the UAE, developed for the Hytecs Interactive Software Developer Technical Assessment.

**Engine:** Unity 2022.3.8f1  
**Platform:** Windows 64-bit  
**Resolution:** 1920 × 1080  
**Languages:** English and Arabic

## Features

- Looping attract screen with touch-to-start interaction.
- Interactive timeline with six historical milestones.
- Interactive 3D aluminium ingot with rotation, zoom and hotspots.
- Five-question quiz with instant feedback and final score.
- English and Arabic localisation with RTL support.
- External JSON content and configurable idle timeout.
- Hidden admin panel.
- Ask Noor AI voice assistant with error and offline handling.

## How to Run

**Windows Build**

1. Extract the provided ZIP file.
2. Launch the application executable (.exe).
3. Touch the screen to begin.

Keep all build files and folders together.

**Unity Editor**

Open the project using Unity 2022.3.8f1, load the museum scene from `Assets/Scenes` and press Play.

Ask Noor requires a microphone, speakers, internet connection, a valid Groq API key and compatible Windows speech voices.

## Content and Configuration

Content files are located under `Assets/StreamingAssets` in the Unity project and `_Data/StreamingAssets` in the Windows build.

- `en.json` — English content.
- `ar.json` — Arabic content.
- `images/` — External content images.

To update content, edit the corresponding JSON file, preserve the existing structure and restart the application. No rebuild is required.

Example timeline entry:

```json
{
  "year": "1975",
  "title": "Founding of DUBAL",
  "description": "The beginning of Dubai's aluminium industry.",
  "imagePath": "images/milestone_1.png"
}
```
## Editing Quiz Questions and Answers

Quiz questions and answers can be updated in en.json and ar.json under quiz.questions.

Example:

{
    "question": "Which metal is lightweight?",
    "options": [
        "Iron",
        "Copper",
        "Aluminium",
        "Lead"
    ],
    "correctIndex": 2
}

question — Question displayed to the visitor.

options — Four available answer choices.

correctIndex — Index of the correct answer.

The correct answer index starts from zero.

The idle timeout is controlled through the `idleTimeoutSeconds` property in the external configuration file.

Ask Noor API credentials are maintained through external configuration and should not be committed to the repository.

### Admin Panel

Tap the top-left corner five times in quick succession to access idle timeout settings, application version, FPS, internet status and exit controls.

## Project Structure

```text
Assets/
├── Fonts/
├── Images/
├── Models/
├── Resources/
├── Scenes/
├── Scripts/
├── StreamingAssets/
├── TextMesh Pro/
├── Textures/
├── ThirdParty/
├── UI/
├── UI Toolkit/
└── Videos/
```

## Technical Decisions

- **Modular architecture:** Separate application logic, UI management, content loading and AI interaction for easier maintenance.
- **JSON-based content:** Allows staff to update educational content without rebuilding.
- **Bilingual interface:** Shared UI with Arabic text shaping, font handling and RTL layout adjustments.
- **State-based AI interaction:** Manages recording, processing, playback and error states.
- **Kiosk reliability:** Automatic idle reset, resource cleanup and error handling.
- **Touch-friendly design:** Large touch targets, smooth transitions and immediate visual feedback.

## Third-Party Plugins and Libraries

| Plugin / Library | Purpose |
|---|---|
| TextMesh Pro | UI typography and text rendering |
| LeanTween | UI animations and transitions |
| Arabic Support | Arabic character shaping and text rendering |

### External Services

| Service | Purpose |
|---|---|
| Groq API | Speech-to-text and AI answer generation |
| Windows System.Speech | Local text-to-speech playback |

Demonstration images, fonts, videos and 3D assets are used for the fictional exhibition.

## AI Tools Used

**ChatGPT:** Used for development planning, C# scripting assistance, debugging, Arabic localisation, AI integration and documentation.

**Groq AI:** Integrated into Ask Noor for speech recognition and language model responses.
