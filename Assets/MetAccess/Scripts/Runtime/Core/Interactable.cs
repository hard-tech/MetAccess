using System;
using UnityEngine;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Tout objet « cliquable » de la simulation : boutons d'interface, porte, lecteur, carton...
    /// Le pointeur (rayon VR ou souris) appelle SetHover() et Activate().
    /// Nécessite un Collider sur le même objet ou un enfant.
    /// </summary>
    public class Interactable : MonoBehaviour
    {
        [Tooltip("Titre affiché dans l'info-bulle au survol.")]
        public string TooltipTitle;
        [Tooltip("Texte affiché dans l'info-bulle au survol (optionnel).")]
        public string TooltipBody;
        /// <summary>Texte dynamique (ex. état courant d'un contact) ajouté à l'info-bulle.</summary>
        public Func<string> DynamicText;
        [Tooltip("Distance maximale d'interaction, en mètres. Oblige à se déplacer pour les objets physiques.")]
        public float MaxDistance = 10f;
        public bool Interactive = true;
        [Tooltip("Afficher l'info-bulle au survol.")]
        public bool ShowTooltip = true;

        public event Action Activated;
        public event Action<bool> HoverChanged;

        public bool IsHovered { get; private set; }

        public void SetHover(bool hovered)
        {
            if (IsHovered == hovered) return;
            IsHovered = hovered;
            HoverChanged?.Invoke(hovered);
        }

        public void Activate()
        {
            if (!Interactive || !isActiveAndEnabled) return;
            Activated?.Invoke();
        }

        public string BuildTooltip()
        {
            var body = TooltipBody;
            if (DynamicText != null)
            {
                var dyn = DynamicText();
                if (!string.IsNullOrEmpty(dyn))
                    body = string.IsNullOrEmpty(body) ? dyn : body + "\n" + dyn;
            }
            return body;
        }

        public static Interactable Add(GameObject go, string title, string body, Action onActivate, float maxDistance = 10f)
        {
            var it = go.GetComponent<Interactable>();
            if (it == null) it = go.AddComponent<Interactable>();
            it.TooltipTitle = title;
            it.TooltipBody = body;
            it.MaxDistance = maxDistance;
            if (onActivate != null) it.Activated += onActivate;
            return it;
        }
    }
}
