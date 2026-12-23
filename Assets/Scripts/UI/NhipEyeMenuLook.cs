using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EchoShade
{
    /// <summary>
    /// Main Menu eye behavior:
    /// - Smoothly tracks the mouse cursor inside a clamped cone around its base orientation.
    /// - On clicking any menu option button, plays a double-blink then fades the iris out.
    /// </summary>
    public class NhipEyeMenuLook : MonoBehaviour
    {
        [Header("Mouse Tracking Cone (degrees)")]
        [Range(1f, 75f)] public float maxYaw = 55f;
        [Range(1f, 50f)] public float maxPitch = 35f;
        public float followSpeed = 8f;
        public bool invertX = false;
        public bool invertY = false;

        [Header("Iris Material (Mat_NhipEye_Lens)")]
        public Renderer lensRenderer;
        public int eyeMaterialIndex = 1;
        public Color irisColor = new Color(0.35f, 0.92f, 1f);
        public float idleIntensity = 2.8f;
        public float blinkPeakIntensity = 5.5f;

        [Header("Double-Blink & Fade Out")]
        public float blinkStepDuration = 0.08f;
        public float fadeOutDuration = 0.45f;
        [Tooltip("If > 0, fades back on after this many seconds (0 = stay off until next interaction).")]
        public float fadeBackDelay = 1.6f;

        Quaternion _baseRot;
        Material _lensMat;
        float _blinkTimer = -1f;
        float _currentGlow = 1f;
        bool _fadedOut;

        void Awake()
        {
            _baseRot = transform.localRotation;
        }

        void Start()
        {
            if (!lensRenderer)
            {
                var model = transform.Find("NhipEye_Model");
                lensRenderer = model ? model.GetComponentInChildren<Renderer>(true) : GetComponentInChildren<Renderer>(true);
            }
            if (lensRenderer)
            {
                var mats = lensRenderer.materials;
                if (mats != null && mats.Length > 0)
                {
                    _lensMat = mats[Mathf.Clamp(eyeMaterialIndex, 0, mats.Length - 1)];
                    _lensMat.EnableKeyword("_EMISSION");
                }
            }

            // Automatically hook all MainMenu buttons without modifying MainMenu.cs
            var menu = FindAnyObjectByType<MainMenu>();
            if (menu)
            {
                foreach (var btn in menu.GetComponentsInChildren<Button>(true))
                {
                    if (btn) btn.onClick.AddListener(TriggerDoubleBlinkFade);
                }
            }
        }

        public void TriggerDoubleBlinkFade()
        {
            _blinkTimer = 0f;
            _fadedOut = false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            UpdateLook(dt);
            UpdateIris(dt);
        }

        void UpdateLook(float dt)
        {
            var cam = Camera.main;
            Vector2 mousePos = ReadMousePosition();
            Quaternion target;

            if (cam)
            {
                // Aim the eye directly at the 3D point on a plane between camera and eye
                float eyeDist = Vector3.Distance(cam.transform.position, transform.position);
                float planeDist = Mathf.Clamp(eyeDist * 0.35f, 1.5f, 5.5f);
                Vector3 worldTarget = cam.ScreenToWorldPoint(new Vector3(mousePos.x, mousePos.y, planeDist));

                // NhipEye_Model's lens points along local -Z (matching pupilOnNegZ = true)
                Vector3 dirWorld = transform.position - worldTarget;
                if (dirWorld.sqrMagnitude > 1e-4f)
                {
                    Quaternion worldLook = Quaternion.LookRotation(dirWorld.normalized, Vector3.up);
                    Quaternion localLook = transform.parent
                        ? Quaternion.Inverse(transform.parent.rotation) * worldLook
                        : worldLook;

                    // Compute signed offset relative to _baseRot and clamp to natural cone
                    Vector3 relEuler = (Quaternion.Inverse(_baseRot) * localLook).eulerAngles;
                    float pitch = NormalizeAngle(relEuler.x);
                    float yaw = NormalizeAngle(relEuler.y);
                    if (invertX) yaw = -yaw;
                    if (invertY) pitch = -pitch;
                    pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);
                    yaw = Mathf.Clamp(yaw, -maxYaw, maxYaw);
                    target = _baseRot * Quaternion.Euler(pitch, yaw, 0f);
                }
                else
                {
                    target = _baseRot;
                }
            }
            else
            {
                float nx = Screen.width > 0 ? Mathf.Clamp((mousePos.x / Screen.width) * 2f - 1f, -1f, 1f) : 0f;
                float ny = Screen.height > 0 ? Mathf.Clamp((mousePos.y / Screen.height) * 2f - 1f, -1f, 1f) : 0f;
                if (invertX) nx = -nx;
                if (invertY) ny = -ny;
                target = _baseRot * Quaternion.Euler(-ny * maxPitch, nx * maxYaw, 0f);
            }

            transform.localRotation = Quaternion.Slerp(transform.localRotation, target, 1f - Mathf.Exp(-followSpeed * dt));
        }

        static float NormalizeAngle(float a)
        {
            while (a > 180f) a -= 360f;
            while (a < -180f) a += 360f;
            return a;
        }

        void UpdateIris(float dt)
        {
            if (!_lensMat) return;

            float intensity;
            if (_blinkTimer >= 0f)
            {
                _blinkTimer += dt;
                float s = Mathf.Max(0.03f, blinkStepDuration);
                float t0 = s;          // blink 1 OFF
                float t1 = s * 2f;     // blink 1 ON
                float t2 = s * 3f;     // blink 2 OFF
                float t3 = s * 4f;     // blink 2 ON peak
                float tFadeEnd = t3 + Mathf.Max(0.05f, fadeOutDuration);

                if (_blinkTimer < t0) intensity = 0f;
                else if (_blinkTimer < t1) intensity = blinkPeakIntensity;
                else if (_blinkTimer < t2) intensity = 0f;
                else if (_blinkTimer < t3) intensity = blinkPeakIntensity;
                else if (_blinkTimer < tFadeEnd)
                {
                    float u = (_blinkTimer - t3) / Mathf.Max(0.05f, fadeOutDuration);
                    intensity = Mathf.Lerp(blinkPeakIntensity, 0f, u * u);
                }
                else
                {
                    intensity = 0f;
                    _fadedOut = true;
                    if (fadeBackDelay > 0f && _blinkTimer >= tFadeEnd + fadeBackDelay)
                    {
                        _blinkTimer = -1f;
                        _fadedOut = false;
                        _currentGlow = 0f;
                    }
                }
                _lensMat.SetColor("_EmissionColor", irisColor * intensity);
            }
            else
            {
                float target = _fadedOut ? 0f : 1f;
                _currentGlow = Mathf.Lerp(_currentGlow, target, 1f - Mathf.Exp(-5f * dt));
                _lensMat.SetColor("_EmissionColor", irisColor * (idleIntensity * _currentGlow));
            }
        }

        static Vector2 ReadMousePosition()
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            return m != null ? m.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.mousePosition;
#else
            return new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
#endif
        }
    }
}
