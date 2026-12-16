using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ARKureAvi
{
    /// <summary>
    /// AR Küre Avı - prototip oyun döngüsü.
    ///
    /// 60 saniye içinde çevrene dağılan kürelere dokun. Altın küre 5 puan, art arda
    /// isabetler seri bonusu verir. Hiçbir pakete bağımlı değil (yalnızca Unity'nin
    /// yerleşik modülleri), bu yüzden AR paketleri kurulmadan da derlenir.
    /// AR kamerası sahnedeki ana kameradır; AR sahnesi yoksa yedek bir kamera açılır.
    ///
    /// Arayüz bilerek OnGUI ile çizildi (paket gerektirmesin diye). Sonraki adımda
    /// uGUI veya UI Toolkit'e taşınmalı.
    /// </summary>
    public class OrbHuntGame : MonoBehaviour
    {
        const string BestKey = "ARKureAvi.Best";

#if ENABLE_LEGACY_INPUT_MANAGER
        const bool LegacyInput = true;
#else
        const bool LegacyInput = false;
#endif

        [Header("Oyun")]
        public float roundSeconds = 60f;
        public int maxOrbs = 7;
        public float spawnInterval = 0.7f;
        public float minDistance = 1.5f;
        public float maxDistance = 4f;
        [Range(0f, 1f)] public float goldenChance = 0.12f;
        public float orbLifetime = 9f;

        enum State { Ready, Playing, GameOver }

        class FloatText
        {
            public string text;
            public Vector2 pos; // GUI koordinatı (sol-üst orijin)
            public float age;
            public Color color;
        }

        static readonly Color[] Palette =
        {
            new Color(0.10f, 0.90f, 1.00f),
            new Color(1.00f, 0.25f, 0.70f),
            new Color(0.55f, 1.00f, 0.25f),
            new Color(1.00f, 0.55f, 0.10f),
        };
        static readonly Color Gold = new Color(1f, 0.82f, 0.1f);

        State state = State.Ready;
        Camera cam;
        AudioSource audioSource;
        AudioClip popClip, goldClip, missClip, endClip;

        readonly List<Orb> orbs = new List<Orb>();
        readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        readonly List<FloatText> floats = new List<FloatText>();

        float timeLeft, spawnTimer, lastHitTime, gameOverTime;
        int score, best, streak, hits, misses;
        bool newBest;

        GUIStyle bigStyle, midStyle, smallStyle;
        float uiScale = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (FindFirstObjectByType<OrbHuntGame>() == null)
                new GameObject("OrbHuntGame").AddComponent<OrbHuntGame>();
        }

        // ------------------------------------------------------------------ yaşam döngüsü

        void Start()
        {
            best = PlayerPrefs.GetInt(BestKey, 0);

            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;

            popClip = MakeTone("pop", 520f, 880f, 0.12f, 0.5f);
            goldClip = MakeTone("gold", 880f, 1760f, 0.25f, 0.5f);
            missClip = MakeTone("miss", 160f, 110f, 0.10f, 0.25f);
            endClip = MakeTone("end", 440f, 220f, 0.50f, 0.5f);

            cam = AcquireCamera();
        }

        void Update()
        {
            if (cam == null) cam = AcquireCamera();
            orbs.RemoveAll(o => o == null);

#if UNITY_EDITOR && ENABLE_LEGACY_INPUT_MANAGER
            EditorLook();
#endif

            if (TryGetTap(out Vector2 tap))
            {
                switch (state)
                {
                    case State.Ready:
                        StartRound();
                        break;
                    case State.Playing:
                        HandleTap(tap);
                        break;
                    case State.GameOver:
                        if (Time.time - gameOverTime > 0.8f) StartRound();
                        break;
                }
            }

            if (state == State.Playing)
            {
                timeLeft -= Time.deltaTime;
                if (streak > 0 && Time.time - lastHitTime > 2.5f) streak = 0;

                spawnTimer -= Time.deltaTime;
                if (spawnTimer <= 0f && orbs.Count < maxOrbs)
                {
                    SpawnOrb();
                    // tur ilerledikçe küreler daha sık çıkar
                    float progress = 1f - Mathf.Clamp01(timeLeft / roundSeconds);
                    spawnTimer = spawnInterval * Mathf.Lerp(1f, 0.55f, progress);
                }

                if (timeLeft <= 0f) EndRound();
            }

            for (int i = floats.Count - 1; i >= 0; i--)
            {
                floats[i].age += Time.deltaTime;
                if (floats[i].age > 0.9f) floats.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------------ oyun mantığı

        void StartRound()
        {
            ClearOrbs();
            score = 0;
            streak = 0;
            hits = 0;
            misses = 0;
            newBest = false;
            timeLeft = roundSeconds;
            spawnTimer = 0f;
            state = State.Playing;

            // başlar başlamaz oyuncu bir şeyler görsün
            for (int i = 0; i < 3; i++) SpawnOrb(true);
        }

        void EndRound()
        {
            state = State.GameOver;
            gameOverTime = Time.time;
            timeLeft = 0f;
            ClearOrbs();

            if (score > best)
            {
                best = score;
                newBest = true;
                PlayerPrefs.SetInt(BestKey, best);
                PlayerPrefs.Save();
            }
            Play(endClip, 1f);
        }

        void ClearOrbs()
        {
            foreach (var o in orbs)
                if (o != null) Destroy(o.gameObject);
            orbs.Clear();
        }

        void HandleTap(Vector2 screenPos)
        {
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(screenPos);
            Physics.SyncTransforms();

            // parmak payı için ince bir SphereCast kullanıyoruz
            if (Physics.SphereCast(ray, 0.12f, out RaycastHit hit, 25f))
            {
                Orb orb = hit.collider.GetComponentInParent<Orb>();
                if (orb != null && !orb.Popped)
                {
                    OnHit(orb, screenPos);
                    return;
                }
            }
            OnMiss(screenPos);
        }

        void OnHit(Orb orb, Vector2 screenPos)
        {
            streak++;
            lastHitTime = Time.time;
            hits++;

            int bonus = streak >= 3 ? streak / 3 : 0;
            int gained = orb.Points + bonus;
            score += gained;

            bool golden = orb.Points > 1;
            orb.Pop();

            Play(golden ? goldClip : popClip, Mathf.Min(1f + 0.06f * streak, 1.8f));
            AddFloat("+" + gained, screenPos, golden ? Gold : Color.white);
        }

        void OnMiss(Vector2 screenPos)
        {
            streak = 0;
            misses++;
            Play(missClip, 1f);
        }

        void SpawnOrb(bool inFront = false)
        {
            if (cam == null) return;

            Vector3 camPos = cam.transform.position;
            float camYaw = cam.transform.eulerAngles.y;

            for (int attempt = 0; attempt < 6; attempt++)
            {
                // yarısı bakılan yönün yakınında, yarısı etrafta
                bool near = inFront || Random.value < 0.5f;
                float yaw = near ? camYaw + Random.Range(-60f, 60f) : Random.Range(0f, 360f);
                float pitch = Random.Range(-15f, 35f);
                Vector3 dir = Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward;
                Vector3 pos = camPos + dir * Random.Range(minDistance, maxDistance);

                if (TooClose(pos)) continue;
                CreateOrb(pos);
                return;
            }
        }

        bool TooClose(Vector3 pos)
        {
            foreach (var o in orbs)
                if (o != null && (o.transform.position - pos).sqrMagnitude < 0.5f * 0.5f)
                    return true;
            return false;
        }

        void CreateOrb(Vector3 pos)
        {
            bool golden = Random.value < goldenChance;

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = golden ? "OrbGold" : "Orb";
            go.transform.position = pos;

            var rend = go.GetComponent<Renderer>();
            rend.sharedMaterial = GetMaterial(golden ? Gold : Palette[Random.Range(0, Palette.Length)]);
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;

            var orb = go.AddComponent<Orb>();
            orb.Init(golden ? 5 : 1, golden ? 0.16f : 0.26f, golden ? orbLifetime * 0.6f : orbLifetime);
            orbs.Add(orb);
        }

        // ------------------------------------------------------------------ kamera, girdi, malzeme, ses

        Camera AcquireCamera()
        {
            Camera c = Camera.main;
            if (c == null) c = FindFirstObjectByType<Camera>();
            if (c == null)
            {
                var go = new GameObject("Fallback Camera");
                go.tag = "MainCamera";
                go.transform.position = new Vector3(0f, 1.6f, 0f);
                c = go.AddComponent<Camera>();
            }
            if (FindFirstObjectByType<AudioListener>() == null)
                c.gameObject.AddComponent<AudioListener>();
            return c;
        }

        bool TryGetTap(out Vector2 pos)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Began)
                {
                    pos = t.position;
                    return true;
                }
            }
            else if (Input.GetMouseButtonDown(0))
            {
                pos = Input.mousePosition;
                return true;
            }
#endif
            pos = Vector2.zero;
            return false;
        }

#if UNITY_EDITOR && ENABLE_LEGACY_INPUT_MANAGER
        // Editörde test: sağ tuşu basılı tutup sürükleyerek etrafa bak.
        float editorYaw, editorPitch;
        bool editorLookInit;

        void EditorLook()
        {
            if (cam == null || !Input.GetMouseButton(1)) return;
            Transform root = cam.transform.root;
            if (!editorLookInit)
            {
                Vector3 e = root.eulerAngles;
                editorYaw = e.y;
                editorPitch = e.x > 180f ? e.x - 360f : e.x;
                editorLookInit = true;
            }
            editorYaw += Input.GetAxis("Mouse X") * 3f;
            editorPitch = Mathf.Clamp(editorPitch - Input.GetAxis("Mouse Y") * 3f, -80f, 80f);
            root.rotation = Quaternion.Euler(editorPitch, editorYaw, 0f);
        }
#endif

        Material GetMaterial(Color c)
        {
            if (materials.TryGetValue(c, out Material cached)) return cached;

            Material m;
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp != null && rp.defaultMaterial != null)
            {
                m = new Material(rp.defaultMaterial);
            }
            else
            {
                Shader sh = Shader.Find("Standard");
                if (sh == null) sh = Shader.Find("Unlit/Color");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                m = new Material(sh);
            }

            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 0.6f);
            }

            materials[c] = m;
            return m;
        }

        static AudioClip MakeTone(string clipName, float freqStart, float freqEnd, float seconds, float volume)
        {
            const int rate = 44100;
            int n = Mathf.CeilToInt(rate * seconds);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float f = Mathf.Lerp(freqStart, freqEnd, t);
                phase += 2f * Mathf.PI * f / rate;
                float env = (1f - t) * (1f - t);
                data[i] = Mathf.Sin(phase) * env * volume;
            }
            var clip = AudioClip.Create(clipName, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void Play(AudioClip clip, float pitch)
        {
            if (audioSource == null || clip == null) return;
            audioSource.pitch = pitch;
            audioSource.PlayOneShot(clip);
        }

        void AddFloat(string text, Vector2 screenPos, Color color)
        {
            floats.Add(new FloatText
            {
                text = text,
                pos = new Vector2(screenPos.x, Screen.height - screenPos.y),
                color = color,
            });
        }

        // ------------------------------------------------------------------ arayüz (OnGUI)

        void EnsureStyles()
        {
            if (bigStyle == null)
            {
                bigStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                midStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                smallStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            }
            uiScale = Mathf.Max(0.5f, Mathf.Min(Screen.width, Screen.height) / 1080f);
            bigStyle.fontSize = Mathf.RoundToInt(84 * uiScale);
            midStyle.fontSize = Mathf.RoundToInt(52 * uiScale);
            smallStyle.fontSize = Mathf.RoundToInt(38 * uiScale);
        }

        void DrawText(Rect r, string text, GUIStyle st, Color c)
        {
            Color old = st.normal.textColor;
            st.normal.textColor = new Color(0f, 0f, 0f, c.a * 0.7f);
            GUI.Label(new Rect(r.x + 2f * uiScale, r.y + 2f * uiScale, r.width, r.height), text, st);
            st.normal.textColor = c;
            GUI.Label(r, text, st);
            st.normal.textColor = old;
        }

        void DrawRect(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            EnsureStyles();

            float w = Screen.width;
            float h = Screen.height;
            float top = Mathf.Max(h - Screen.safeArea.yMax, 0f) + 20f * uiScale;
            float pad = 30f * uiScale;

            if (state == State.Playing)
            {
                // süre çubuğu
                float frac = Mathf.Clamp01(timeLeft / roundSeconds);
                Color bar = timeLeft < 10f ? new Color(1f, 0.3f, 0.3f) : new Color(0.1f, 0.9f, 1f);
                DrawRect(new Rect(0f, 0f, w * frac, 10f * uiScale), bar);

                DrawText(new Rect(pad, top, w * 0.5f - pad, 70f * uiScale), "SKOR " + score, midStyle, Color.white);
                DrawText(new Rect(w * 0.5f, top, w * 0.5f - pad, 70f * uiScale), Mathf.CeilToInt(timeLeft) + " sn", midStyle, bar);

                if (streak >= 3)
                    DrawText(new Rect(0f, top + 70f * uiScale, w, 60f * uiScale), "SERİ x" + streak, midStyle, Gold);
            }
            else if (state == State.Ready)
            {
                DrawRect(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.45f));
                DrawText(new Rect(pad, h * 0.25f, w - 2f * pad, 120f * uiScale), "AR KÜRE AVI", bigStyle, Color.white);
                DrawText(new Rect(pad, h * 0.25f + 140f * uiScale, w - 2f * pad, 260f * uiScale),
                    "Telefonu çevrende gezdir,\nhavadaki kürelere dokun.\nAltın küre = 5 puan. Art arda vur, seri bonusu kazan.",
                    smallStyle, Color.white);
                DrawText(new Rect(pad, h * 0.62f, w - 2f * pad, 80f * uiScale), "Başlamak için dokun", midStyle, Gold);
                if (best > 0)
                    DrawText(new Rect(pad, h * 0.62f + 90f * uiScale, w - 2f * pad, 60f * uiScale), "En iyi: " + best, smallStyle, Color.white);
            }
            else // GameOver
            {
                DrawRect(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.55f));
                DrawText(new Rect(pad, h * 0.22f, w - 2f * pad, 120f * uiScale), "SÜRE BİTTİ", bigStyle, Color.white);
                DrawText(new Rect(pad, h * 0.22f + 140f * uiScale, w - 2f * pad, 90f * uiScale), "Skor: " + score, bigStyle, Gold);
                string bestLine = newBest ? "Yeni rekor!" : "En iyi: " + best;
                DrawText(new Rect(pad, h * 0.22f + 250f * uiScale, w - 2f * pad, 70f * uiScale), bestLine, midStyle, Color.white);
                DrawText(new Rect(pad, h * 0.22f + 330f * uiScale, w - 2f * pad, 60f * uiScale),
                    "İsabet " + hits + "   Iska " + misses, smallStyle, Color.white);
                if (Time.time - gameOverTime > 0.8f)
                    DrawText(new Rect(pad, h * 0.65f, w - 2f * pad, 80f * uiScale), "Tekrar için dokun", midStyle, Gold);
            }

            // uçuşan "+puan" yazıları
            foreach (var f in floats)
            {
                float k = f.age / 0.9f;
                Color c = f.color;
                c.a = 1f - k;
                DrawText(new Rect(f.pos.x - 100f * uiScale, f.pos.y - (60f + 90f * k) * uiScale, 200f * uiScale, 60f * uiScale), f.text, midStyle, c);
            }

            if (!LegacyInput)
                DrawText(new Rect(pad, h - 150f * uiScale, w - 2f * pad, 120f * uiScale),
                    "Dokunma çalışmıyor: Project Settings > Player > Active Input Handling = Both yap.",
                    smallStyle, new Color(1f, 0.4f, 0.4f));
        }
    }
}
