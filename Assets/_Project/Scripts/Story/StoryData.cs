using System;

namespace Nachtschicht
{
    // Datenmodelle zu den JSON-Dateien in Assets/_Project/Data/Story.
    // JsonUtility kann keine Dictionaries, deshalb überall Arrays.

    // ---- story.json ----
    [Serializable]
    public class StoryFile
    {
        public string startTime = "00:00";
        public float gameMinutesPerSecond = 0.1f;
        public StoryEvent[] events = new StoryEvent[0];
    }

    [Serializable]
    public class StoryEvent
    {
        public string id;
        public string on;           // Signal: gameStart, sat, fileOpened, flag, chatFinished ...
        public string target;       // optional: ID, auf die sich das Signal beziehen muss
        public string[] conditions; // Flags, die gesetzt sein müssen; "!name" = darf nicht gesetzt sein
        public bool repeat;
        public StoryAction[] actions = new StoryAction[0];
    }

    [Serializable]
    public class StoryAction
    {
        public string type;   // wait, mail, chat, sound, loop, thought, objective, toast, setFlag, flicker, vibrate, setAct, blackout
        public string id;
        public string text;
        public float value;
    }

    // ---- mails.json ----
    [Serializable]
    public class MailFile
    {
        public MailData[] mails = new MailData[0];
    }

    [Serializable]
    public class MailData
    {
        public string id;
        public string from;
        public string subject;
        public string body;
    }

    // ---- files.json ----
    [Serializable]
    public class FileSystemData
    {
        public FolderData[] folders = new FolderData[0];
        public FileData[] files = new FileData[0];
        public AssignmentData[] assignments = new AssignmentData[0];
    }

    [Serializable]
    public class FolderData
    {
        public string id;
        public string name;
        public string parent;   // leer = oberste Ebene
        public string password; // leer = offen
    }

    [Serializable]
    public class FileData
    {
        public string id;
        public string folder;
        public string name;
        public string type;         // text, log, image, video
        public string date;
        public string size;
        public string text;         // Inhalt bzw. Bildunterschrift
        public string image;        // Schlüssel für ProceduralImages
        public string requiredFlag; // erst sichtbar, wenn dieses Flag gesetzt ist
        public string category;     // erwartete Einstufung: unbedenklich, privat, auffaellig
    }

    [Serializable]
    public class AssignmentData
    {
        public string id;
        public string title;
        public string requiredFlag;
        public string[] files;
    }

    // ---- chats.json ----
    [Serializable]
    public class ChatFile
    {
        public ContactData[] contacts = new ContactData[0];
        public ConversationData[] conversations = new ConversationData[0];
    }

    [Serializable]
    public class ContactData
    {
        public string id;
        public string name;
        public string color;
    }

    [Serializable]
    public class ConversationData
    {
        public string id;
        public string contact;
        public ChatNode[] nodes = new ChatNode[0]; // der erste Knoten ist der Start
    }

    [Serializable]
    public class ChatNode
    {
        public string id;
        public ChatLine[] lines = new ChatLine[0];
        public ChatReply[] replies = new ChatReply[0];
        public string next; // nur ohne Antworten; leer = Gespräch beendet
    }

    [Serializable]
    public class ChatLine
    {
        public string text;
        public float delay = 2f; // Tippdauer in Sekunden
    }

    [Serializable]
    public class ChatReply
    {
        public string text;
        public string next;
        public string[] flags;
    }
}
