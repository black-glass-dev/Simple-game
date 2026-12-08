using System.Collections;
using UnityEngine;

namespace LanternsOfSaltwind.UI
{
    /// <summary>Tiny unscaled breathing and occasional blink for the replaceable story portrait.</summary>
    public sealed class PortraitIdle : MonoBehaviour
    {
        private RectTransform eyes;
        private Vector3 portraitScale;
        private Vector3 eyeScale;
        private Quaternion portraitRotation;
        private Coroutine reactionRoutine;

        public void Initialize(RectTransform eyeVisual)
        {
            eyes = eyeVisual;
            portraitScale = transform.localScale;
            portraitRotation = transform.localRotation;
            eyeScale = eyes.localScale;
            StartCoroutine(Breathe());
            StartCoroutine(Blink());
        }

        public void React()
        {
            if (reactionRoutine != null) StopCoroutine(reactionRoutine);
            transform.localRotation = portraitRotation;
            reactionRoutine = StartCoroutine(ReactOnce());
        }

        private IEnumerator ReactOnce()
        {
            const float duration = 0.32f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float angle = Mathf.Sin(elapsed / duration * Mathf.PI * 2f) * 3.5f;
                transform.localRotation = portraitRotation * Quaternion.Euler(0f, 0f, angle);
                yield return null;
            }
            transform.localRotation = portraitRotation;
            reactionRoutine = null;
        }

        private IEnumerator Breathe()
        {
            while (true)
            {
                float elapsed = 0f;
                while (elapsed < 3.2f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float scale = 1f + 0.012f * Mathf.Sin(elapsed / 3.2f * Mathf.PI * 2f);
                    transform.localScale = portraitScale * scale;
                    yield return null;
                }
                transform.localScale = portraitScale;
            }
        }

        private IEnumerator Blink()
        {
            while (true)
            {
                yield return new WaitForSecondsRealtime(Random.Range(2.8f, 5.2f));
                if (eyes == null) yield break;
                eyes.localScale = new Vector3(eyeScale.x, eyeScale.y * 0.12f, eyeScale.z);
                yield return new WaitForSecondsRealtime(0.09f);
                if (eyes != null) eyes.localScale = eyeScale;
            }
        }
    }
}
