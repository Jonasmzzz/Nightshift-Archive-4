using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Basis für alles, was man mit [E] benutzen kann. Braucht einen Collider (selbst oder im Kind).</summary>
    public abstract class Interactable : MonoBehaviour
    {
        /// <summary>Hinweistext ohne "[E]". Leer = nicht benutzbar.</summary>
        public abstract string Prompt { get; }

        public abstract void Interact();
    }
}
