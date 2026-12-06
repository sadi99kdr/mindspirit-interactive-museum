using System;

// Field names match en.json / ar.json and config.json exactly.
[Serializable] public class KioskConfig
{
    public int idleTimeoutSeconds = 75;
    public string defaultLanguage = "EN";
}

[Serializable] public class KioskContentData
{
    public AttractContent attract = new AttractContent();
    public CommonContent common = new CommonContent();
    public MainMenuContent mainMenu = new MainMenuContent();
    public TimelineContent timeline = new TimelineContent();
    public IngotContent ingot = new IngotContent();
    public QuizContent quiz = new QuizContent();
}

[Serializable] public class AttractContent { public string title, touchToBegin; }

[Serializable] public class CommonContent { public string mainMenuButton, mainMenuButtonForward, nextButton; }

[Serializable] public class MainMenuContent { public string title, subtitle; public MenuCard[] cards; }

[Serializable] public class MenuCard { public string id, title, description, cta; }

[Serializable] public class TimelineContent { public string title, subtitle; public Milestone[] milestones; }

[Serializable] public class Milestone { public string year, title, description, imagePath; }

[Serializable] public class IngotContent
{
    public string title, subtitle, rotateHint, zoomHint, resetViewButton, footerHint;
    public Hotspot[] hotspots;
}

[Serializable] public class Hotspot { public string id, tag, title, description; }

[Serializable] public class QuizContent
{
    public string title, subtitle, progressFormat, footerHint;
    public string[] optionLabels;
    public Question[] questions;
    public QuizResults results = new QuizResults();
}

[Serializable] public class Question { public string question; public string[] options; public int correctIndex; }

[Serializable] public class QuizResults
{
    public string title, subtitle, scoreLabel, playAgainButton;
    public string[] feedbackMessages;
}
