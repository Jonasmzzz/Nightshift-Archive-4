using TMPro;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Die Frist der Auktion als Anzeige in der Regie.</summary>
    public class AuctionClock : MonoBehaviour
    {
        public TextMeshPro label;

        void Update()
        {
            var story = StoryDirector.Instance;
            if (story == null) return;
            int left = Mathf.CeilToInt(story.Auction);
            string text = left > 0 ? $"{left / 60}:{left % 60:00}" : "--:--";
            if (label.text != text) label.text = text;
        }
    }
}
