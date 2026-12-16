using System.Collections;
using UnityEngine;

namespace ARKureAvi
{
    /// <summary>
    /// Havada duran tek bir küre. Belirir, hafifçe süzülür, süresi dolunca söner.
    /// Dokunulursa Pop() ile patlar.
    /// </summary>
    public class Orb : MonoBehaviour
    {
        public int Points { get; private set; } = 1;
        public bool Popped { get; private set; }

        float lifetime = 9f;
        float size = 0.26f;
        float age;
        float phase;
        Vector3 basePos;
        Collider col;

        public void Init(int points, float diameter, float life)
        {
            Points = points;
            size = diameter;
            lifetime = life;
            basePos = transform.position;
            phase = Random.value * Mathf.PI * 2f;
            col = GetComponent<Collider>();
            transform.localScale = Vector3.zero;
        }

        void Update()
        {
            if (Popped) return;

            age += Time.deltaTime;
            float appear = Mathf.SmoothStep(0f, 1f, age / 0.35f);
            float fade = Mathf.Clamp01((lifetime - age) / 1f);

            transform.localScale = Vector3.one * (size * appear * fade);
            transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * 1.6f + phase) * 0.05f);

            if (age >= lifetime) Destroy(gameObject);
        }

        public void Pop()
        {
            if (Popped) return;
            Popped = true;
            if (col != null) col.enabled = false;
            StartCoroutine(PopRoutine());
        }

        IEnumerator PopRoutine()
        {
            const float duration = 0.18f;
            float start = transform.localScale.x;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                // önce hızla şişer, sonra sönüp kaybolur
                float f = k < 0.3f
                    ? Mathf.Lerp(1f, 1.35f, k / 0.3f)
                    : Mathf.Lerp(1.35f, 0f, (k - 0.3f) / 0.7f);
                transform.localScale = Vector3.one * (start * f);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
