using UnityEngine;
using UnityEngine.UI;

namespace LanternsOfSaltwind.UI
{
    public enum PortraitEmotion
    {
        Neutral,
        Curious,
        Delighted,
        Worried,
        Sad,
        Determined,
        Surprised
    }

    /// <summary>Replaceable ASCII-feature expression rig for the temporary story portrait.</summary>
    public sealed class PortraitExpression : MonoBehaviour
    {
        private Text brows;
        private Text eyes;
        private Text mouth;

        public void Initialize(Text eyebrowText, Text eyeText, Text mouthText)
        {
            brows = eyebrowText;
            eyes = eyeText;
            mouth = mouthText;
            SetEmotion(PortraitEmotion.Neutral);
        }

        public void SetEmotion(PortraitEmotion emotion)
        {
            if (brows == null || eyes == null || mouth == null) return;
            switch (emotion)
            {
                case PortraitEmotion.Curious:
                    brows.text = "^   ^"; eyes.text = "o   O"; mouth.text = "o"; break;
                case PortraitEmotion.Delighted:
                    brows.text = "^   ^"; eyes.text = "o   o"; mouth.text = "w"; break;
                case PortraitEmotion.Worried:
                    brows.text = "\\   /"; eyes.text = "o   o"; mouth.text = "-"; break;
                case PortraitEmotion.Sad:
                    brows.text = "/   \\"; eyes.text = "o   o"; mouth.text = "u"; break;
                case PortraitEmotion.Determined:
                    brows.text = "-   -"; eyes.text = "o   o"; mouth.text = "-"; break;
                case PortraitEmotion.Surprised:
                    brows.text = "^   ^"; eyes.text = "O   O"; mouth.text = "o"; break;
                default:
                    brows.text = "-   -"; eyes.text = "o   o"; mouth.text = "-"; break;
            }
        }
    }
}
