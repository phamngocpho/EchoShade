using UnityEngine;

namespace EchoShade
{
    /// <summary>
    /// End-scene ambient eye saccade loop:
    /// rests briefly, then flicks to a new point inside a narrow cone using a sharp
    /// slow-in / fast-mid / slow-out curve, repeating forever around its starting orientation.
    /// </summary>
    public class NhipEyeIdleLook : MonoBehaviour
    {
        [Header("Look Cone (degrees around base rotation)")]
        [Range(1f, 35f)] public float maxYaw = 14f;
        [Range(1f, 20f)] public float maxPitch = 7f;

        [Header("Timing (seconds)")]
        public float minPause = 1.5f;
        public float maxPause = 2.8f;
        public float moveDuration = 0.28f;
        [Tooltip("Chance to perform a quick second glance before resting again.")]
        [Range(0f, 1f)] public float doubleGlanceChance = 0.45f;
        public float doubleGlanceHold = 0.45f;

        [Header("Easing (slow in/out, fast middle)")]
        [Tooltip("Sharpness of S-curve (higher = faster middle snap).")]
        [Range(1f, 6f)] public float easeSharpness = 3.2f;

        [Header("Iris Power Toggle (OFF at rest, ON when glancing)")]
        public bool flashOnGlance = true;
        public Renderer lensRenderer;
        public int eyeMaterialIndex = 1;
        public Color flashColor = new Color(0.35f, 0.92f, 1f);
        public float flashIntensity = 4.0f;
        public float turnOnSpeed = 18f;
        public float turnOffSpeed = 5f;
        [Tooltip("Extra seconds to keep the eye lit after arriving at the glance target.")]
        public float litHoldAfterMove = 0.25f;

        Quaternion _baseRot;
        Quaternion _fromRot;
        Quaternion _toRot;
        float _timer;
        float _waitDur;
        bool _moving;
        int _glancesLeft;
        Material _lensMat;
        float _glowLevel;
        float _litUntil;

        void Awake()
        {
            _baseRot = transform.localRotation;
            _fromRot = _baseRot;
            _toRot = _baseRot;
            _waitDur = Random.Range(minPause, maxPause);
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
                    if (flashOnGlance)
                        _lensMat.SetColor("_EmissionColor", Color.black);
                }
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _timer += dt;
            if (_moving)
            {
                float u = Mathf.Clamp01(_timer / Mathf.Max(0.05f, moveDuration));
                float e = SharpEaseInOut(u, easeSharpness);
                transform.localRotation = Quaternion.SlerpUnclamped(_fromRot, _toRot, e);
                if (u >= 1f)
                {
                    _moving = false;
                    _timer = 0f;
                    _litUntil = Time.time + litHoldAfterMove;
                    if (_glancesLeft > 0)
                    {
                        _glancesLeft--;
                        _waitDur = doubleGlanceHold;
                    }
                    else
                    {
                        _waitDur = Random.Range(minPause, maxPause);
                    }
                }
            }
            else if (_timer >= _waitDur)
            {
                StartNextGlance();
            }

            if (_lensMat && flashOnGlance)
            {
                bool shouldBeLit = _moving || _glancesLeft > 0 || Time.time < _litUntil;
                float target = shouldBeLit ? 1f : 0f;
                float spd = shouldBeLit ? turnOnSpeed : turnOffSpeed;
                _glowLevel = Mathf.Lerp(_glowLevel, target, 1f - Mathf.Exp(-spd * dt));
                if (_glowLevel < 0.005f && target == 0f) _glowLevel = 0f;
                _lensMat.SetColor("_EmissionColor", flashColor * (flashIntensity * _glowLevel));
            }
        }

        void StartNextGlance()
        {
            _fromRot = transform.localRotation;
            bool returnCenter = _glancesLeft == 0 && Random.value < 0.25f;
            float yaw = returnCenter ? 0f : Random.Range(-maxYaw, maxYaw);
            float pitch = returnCenter ? 0f : Random.Range(-maxPitch, maxPitch);
            _toRot = _baseRot * Quaternion.Euler(pitch, yaw, 0f);
            if (_glancesLeft == 0 && Random.value < doubleGlanceChance)
                _glancesLeft = 1;
            _moving = true;
            _timer = 0f;
        }

        /// <summary>Slow start, fast middle snap, slow settle (power S-curve).</summary>
        static float SharpEaseInOut(float t, float p)
        {
            float a = Mathf.Pow(t, p);
            float b = Mathf.Pow(1f - t, p);
            return a / Mathf.Max(1e-6f, a + b);
        }
    }
}
