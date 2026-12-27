using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Schaltet ein Objekt ein, sobald ein Story-Flag gesetzt ist, mit "hide" stattdessen aus.</summary>
    public class FlagObject : MonoBehaviour
    {
        public string flag;
        public GameObject target;
        public bool hide;

        void Update()
        {
            var story = StoryDirector.Instance;
            bool wanted = (story != null && story.HasFlag(flag)) != hide;
            if (target.activeSelf != wanted) target.SetActive(wanted);
        }
    }
}
