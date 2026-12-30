using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Alles, was einen Spielstand ausmacht (wird als JSON abgelegt).</summary>
    [Serializable]
    public class SaveData
    {
        public int version = SaveSystem.Version;
        public string savedAt;          // Uhrzeit am Rechner, nur für die Anzeige
        public StorySave story = new StorySave();
        public DesktopSave desktop = new DesktopSave();
        public PhoneSave phone = new PhoneSave();
        public WorldSave world = new WorldSave();
    }

    [Serializable]
    public class StorySave
    {
        public int act;
        public float minutes;
        public float countdown;
        public float auction;           // Restzeit der Auktion
        public float playSeconds;       // so lange läuft diese Schicht schon
        public float chapterStart;      // Spielzeit, bei der das laufende Kapitel begann
        public string objective;
        public List<string> flags = new List<string>();
        public List<string> fired = new List<string>();
        public List<RunningSave> running = new List<RunningSave>();   // Ereignisse mitten in der Ausführung
        public List<LoopSave> loops = new List<LoopSave>();
    }

    [Serializable]
    public class RunningSave
    {
        public string id;
        public int next;
        public float wait;
    }

    [Serializable]
    public class LoopSave
    {
        public string id;
        public float volume;
    }

    [Serializable]
    public class DesktopSave
    {
        public List<MailSave> inbox = new List<MailSave>();
        public List<string> opened = new List<string>();
        public List<MarkSave> marks = new List<MarkSave>();
        public List<string> unlocked = new List<string>();
        public List<string> uploaded = new List<string>();
        // Miner, Shop und Spiele (siehe Wallet)
        public float coins;
        public bool mining;
        public float heat;
        public int charges;
        public List<string> owned = new List<string>();
        public List<ScoreSave> scores = new List<ScoreSave>();
    }

    [Serializable]
    public class ScoreSave
    {
        public string game;
        public int points;
    }

    [Serializable]
    public class MailSave
    {
        public string id;
        public string time;
        public bool read;
    }

    [Serializable]
    public class MarkSave
    {
        public string file;
        public string category;
    }

    [Serializable]
    public class PhoneSave
    {
        public float battery;
        public int activity;
        public List<string> started = new List<string>();
        public List<ThreadSave> threads = new List<ThreadSave>();
    }

    [Serializable]
    public class ThreadSave
    {
        public string contact;
        public int unread;
        public int lastActivity;
        public string conversation;     // laufendes Gespräch, leer = keins
        public string node;             // aktueller Knoten, leer = am Ende
        public int line;                // so viele Zeilen des Knotens sind schon angekommen
        public List<string> queue = new List<string>();
        public List<MessageSave> messages = new List<MessageSave>();
    }

    [Serializable]
    public class MessageSave
    {
        public string text;
        public bool own;
        public string time;
    }

    [Serializable]
    public class WorldSave
    {
        public Vector3 position;
        public float yaw, pitch;
        public bool seated;
        public bool doorLocked;
        public bool doorOpen, houseDoorOpen;
        public List<string> lightsOn = new List<string>();
        public List<InspectSave> inspected = new List<InspectSave>();
        // Inventar und eigene Kamera
        public List<string> items = new List<string>();
        public string held;
        public bool lampOff;
        public bool cameraPlaced;
        public Vector3 cameraPosition;
        public Quaternion cameraRotation;
    }

    [Serializable]
    public class InspectSave
    {
        public string id;
        public int index;
    }
}
