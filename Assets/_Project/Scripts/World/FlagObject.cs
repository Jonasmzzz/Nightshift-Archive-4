using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Schaltet ein Objekt ein, sobald ein Story-Flag gesetzt ist.</summary>
    public class FlagObject : MonoBehaviour
    {
        public string flag;
        public GameObject target;

        void Update()
        {
            var story = StoryDirector.Instance;
            bool wanted = story != null && story.HasFlag(flag);
            if (target.activeSelf != wanted) target.SetActive(wanted);
        }
    }
}
