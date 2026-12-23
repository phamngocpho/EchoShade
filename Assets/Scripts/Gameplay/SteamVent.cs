using UnityEngine;

namespace EchoShade
{
    /// <summary>
    /// ONG XA HOI (Man 1 v3.1, phan doan "di cham quan sat"): cot hoi phun theo THOI GIAN MAN o mot lan.
    /// Phun trong [onFrom, onTo] (gay mat mau, day sang lan kia). Truoc do warnLead giay man hoi bat dau ri ra
    /// de nguoi choi di cham nhin truoc. Vi thoi gian = vi tri nen dung im thi hoi cung dung (thanh pho nin tho).
    /// </summary>
    public class SteamVent : TimelineObject
    {
        public float onFrom = 10f, onTo = 11f;
        public float warnLead = 1.5f;
        [Tooltip("Thoi gian hau suy giam sau onTo (giay man, khong gay sat thuong).")]
        public float decayLead = 0.6f;
        public Transform plume;
        public Hazard hazard;
        public float fullHeight = 2.6f;
        public Renderer plumeRenderer;
        [Header("Ribbon VFX mode (optional)")]
        [Tooltip("Bat khi dung SteamVent_Plume.fbx + shader EchoShade/SteamPlumeURP.")]
        public bool useShaderPlume = false;
        [Tooltip("Chieu cao co ban cua mesh plume (m).")]
        public float plumeBaseHeight = 3.85f;
        public Renderer warnRimRenderer;

        Material _mat;
        MaterialPropertyBlock _mpb;
        MaterialPropertyBlock _rimMpb;
        static readonly int DensityId = Shader.PropertyToID("_SteamDensity");
        static readonly int GlowId = Shader.PropertyToID("_SteamGlow");
        static readonly int PhaseId = Shader.PropertyToID("_SteamPhaseTime");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            if (plumeRenderer && !useShaderPlume) _mat = plumeRenderer.material;
            _mpb = new MaterialPropertyBlock();
            _rimMpb = new MaterialPropertyBlock();
        }

        public bool IsOn(float t) => t >= onFrom && t <= onTo;

        public override void Evaluate(float t)
        {
            bool on = IsOn(t);
            if (hazard) hazard.active = on;

            if (useShaderPlume)
            {
                EvaluateShaderPlume(t, on);
                return;
            }

            float h;
            if (on) h = fullHeight * (0.85f + 0.15f * Mathf.Sin(t * 40f));
            else if (t >= onFrom - warnLead && t < onFrom) h = Mathf.Lerp(0.08f, 0.6f, (t - (onFrom - warnLead)) / warnLead);
            else h = 0.04f;
            if (plume)
            {
                var s = plume.localScale; s.y = h; plume.localScale = s;
                var p = plume.localPosition; p.y = h * 0.5f + 0.1f; plume.localPosition = p;
            }
            if (_mat) { _mat.EnableKeyword("_EMISSION"); _mat.SetColor("_EmissionColor", (on ? new Color(1f, 0.55f, 0.35f) : new Color(0.7f, 0.75f, 0.8f)) * (on ? 1.4f : 0.4f)); }
        }

        void EvaluateShaderPlume(float t, bool on)
        {
            float zScale = 0.14f;
            float xyScale = 0.78f;
            float density = 0.14f;
            float glow = 0.25f;
            float shake = 0f;
            float rimGlow = 0.25f;

            if (t >= onFrom - warnLead && t < onFrom)
            {
                float u = Mathf.Clamp01((t - (onFrom - warnLead)) / Mathf.Max(0.01f, warnLead));
                zScale = Mathf.Lerp(0.15f, 0.38f, u);
                xyScale = Mathf.Lerp(0.74f, 0.86f, u);
                density = Mathf.Lerp(0.20f, 0.52f, u);
                glow = Mathf.Lerp(0.35f, 0.80f, u);
                rimGlow = Mathf.Lerp(0.4f, 1.8f, u);
                shake = 0.012f * u;
            }
            else if (on)
            {
                float u = Mathf.Clamp01((t - onFrom) / Mathf.Max(0.01f, onTo - onFrom));
                // Escalate fiercely toward the end of the burst (matches Blender F25-F34)
                float late = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 1f, u));
                float pulse = Mathf.Sin(t * 38f) * (0.06f + 0.14f * late);
                zScale = Mathf.Lerp(0.90f, 1.14f, late) + pulse;
                xyScale = Mathf.Lerp(0.96f, 1.14f, late) + 0.06f * Mathf.Cos(t * 43f) * late;
                density = Mathf.Lerp(0.95f, 1.25f, late);
                glow = Mathf.Lerp(1.70f, 3.00f, late);
                rimGlow = Mathf.Lerp(2.4f, 4.2f, late);
                shake = 0.03f + 0.09f * late;
            }
            else if (t > onTo && t <= onTo + decayLead)
            {
                // Linger / decay tail (safe: hazard.active is false!)
                float u = Mathf.Clamp01((t - onTo) / Mathf.Max(0.01f, decayLead));
                zScale = Mathf.Lerp(1.12f, 1.24f, u);
                xyScale = Mathf.Lerp(1.14f, 1.38f, u);
                density = Mathf.Lerp(0.82f, 0.0f, u * u);
                glow = Mathf.Lerp(1.40f, 0.0f, u);
                rimGlow = Mathf.Lerp(1.8f, 0.25f, u);
                shake = 0.04f * (1f - u);
            }

            if (plume)
            {
                float baseRatio = fullHeight / Mathf.Max(0.5f, plumeBaseHeight * 0.70f);
                plume.localScale = new Vector3(xyScale, zScale * baseRatio, xyScale);
                float ox = shake * Mathf.Sin(t * 53f);
                float oz = shake * Mathf.Cos(t * 61f);
                plume.localPosition = new Vector3(ox, 0.14f, oz);
            }

            if (plumeRenderer)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                plumeRenderer.GetPropertyBlock(_mpb);
                _mpb.SetFloat(DensityId, density);
                _mpb.SetFloat(GlowId, glow);
                _mpb.SetFloat(PhaseId, t);
                plumeRenderer.SetPropertyBlock(_mpb);
            }

            if (warnRimRenderer)
            {
                if (_rimMpb == null) _rimMpb = new MaterialPropertyBlock();
                warnRimRenderer.GetPropertyBlock(_rimMpb);
                Color rc = on ? new Color(1f, 0.42f, 0.14f) : new Color(0.85f, 0.65f, 0.45f);
                _rimMpb.SetColor(EmissionColorId, rc * rimGlow);
                warnRimRenderer.SetPropertyBlock(_rimMpb);
            }
        }
    }
}
