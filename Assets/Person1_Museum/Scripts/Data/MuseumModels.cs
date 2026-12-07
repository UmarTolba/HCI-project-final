using System;
using System.Collections.Generic;

namespace GameMuseum.Person1.Data
{
    public enum MuseumLanguage
    {
        English = 0,
        Arabic = 1
    }

    public enum MuseumSection
    {
        PieHub = 0,
        GameDetails = 1,
        TrailerVideo = 2,
        QuizPuzzleActivity = 3,
        ControllerComparison = 4,
        ARView = 5
    }

    [Serializable]
    public class LocalizedText
    {
        public string en;
        public string ar;

        public LocalizedText() { }

        public LocalizedText(string english, string arabic)
        {
            en = english;
            ar = arabic;
        }

        public string Get(MuseumLanguage lang)
        {
            if (lang == MuseumLanguage.Arabic && !string.IsNullOrEmpty(ar))
                return ar;
            return en ?? string.Empty;
        }
    }

    [Serializable]
    public class QuizQuestionRecord
    {
        public LocalizedText question;
        public LocalizedText[] options;
        public int correctIndex;
    }

    [Serializable]
    public class GameRecord
    {
        public string id;
        public LocalizedText title;
        public LocalizedText platformGeneration;
        public int releaseYear;
        public LocalizedText summary;
        public LocalizedText historyDetails;
        public string trailerPath;
        public string educationalVideoPath;
        public string vuforiaTargetId;
        public string characterId;
        public QuizQuestionRecord[] quizQuestions;
    }

    [Serializable]
    public class ControllerRecord
    {
        public string id;
        public string displayName;
        public string comparisonGroup;
        public LocalizedText platform;
        public LocalizedText generation;
        public int releaseYear;
        public LocalizedText description;
        public LocalizedText keyFeatures;
        public LocalizedText improvements;
    }

    [Serializable]
    public class MuseumCataloguePayload
    {
        public GameRecord[] games;
        public ControllerRecord[] controllers;
    }

    /// <summary>
    /// Matches the integration event format in AGENTS.md so Person 4's Java socket router
    /// can drive Person 1's UI without coupling to Person 2/4 internals.
    /// </summary>
    [Serializable]
    public class MuseumIncomingEvent
    {
        public string @event;
        public string object_type;
        public string object_name;
        public float confidence;
        public string gesture;
        public string action;
        public string trajectory_type;
        public string tracking_id;
        public float x;
        public float y;
        public string area;
        public int duration_ms;
        public string language;
        public string visitor_id;
        public string visitor_label;
        public string context_key;
        public string context_value;
    }
}
