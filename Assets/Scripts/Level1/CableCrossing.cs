using System.Collections;
using UnityEngine;

namespace EchoShade
{
    /// <summary>
    /// Man 1 - day cap qua hem (tu hookPointX = 8.4 den landingX = 11.2).
    /// Co moc trong tay:
    ///   - Di toi cot A (8.4) sang phai hoac bam E => treo moc len day cap va truot sang phai (11.2).
    ///   - Di toi cot B (11.2) sang trai hoac bam E => treo moc len day cap va truot nguoc ve trai (8.4).
    /// Khong co moc: buoc vao hem la roi (KillZone: -1 HP, ve hom thu).
    /// Khi truot sang phai, X tang nen thoi gian van chay thuan; khi truot ve trai, thoi gian tua nguoc tu nhien.
    /// </summary>
    public class CableCrossing : MonoBehaviour
    {
        public HoldableItem requiredItem;
        public KhangController khang;
        public Transform cable;
        public float hookPointX = 8.4f;
        public float zoneHalfWidth = 0.5f;
        public float landingX = 11.2f;
        public float crossDuration = 1.0f;
        public float sag = 0.22f;

        [Header("Hook Visual on Cable")]
        [Tooltip("Goc xoay cua moc khi treo len day cap (Facing=+1). Z=+90 dua dau cong moc len tren day.")]
        public Vector3 hookOnCableEuler = new Vector3(0f, 0f, 90f);
        [Tooltip("Ha tam moc xuong duoi tam day cap de long cong om sat day.")]
        public float hookDropFromCable = 0.27f;
        [Tooltip("Khang treo duoi tam moc mot khoang Y nay (met).")]
        public float khangHangBelowHook = 1.0f;
        [Tooltip("Dich X cua Khang so voi tam moc khi du (de 2 tay om dung can go thay vi lech ra ngoai).")]
        public float khangHandleOffsetX = -0.14f;
        [Tooltip("Day Z cua moc ra sau day cap (+Z vi camera o -Z) de day cap che mot phan long cong moc.")]
        public float hookBehindCableZ = 0.045f;
        [Tooltip("Thoi gian nghi ngan sau khi dap xuong mai de khong tu truot nguoc ngay.")]
        public float reenterCooldown = 0.45f;

        public bool IsCrossing { get; private set; }
        public int Crossings { get; private set; }

        float _cooldownUntil;
        KhangInteractor _interactor;

        bool HasHook => requiredItem && requiredItem.State == HoldableItem.ItemState.Held;
        bool InStartZone => khang && Mathf.Abs(khang.transform.position.x - hookPointX) <= zoneHalfWidth;
        bool InEndZone => khang && Mathf.Abs(khang.transform.position.x - landingX) <= zoneHalfWidth;

        void Start()
        {
            if (!cable)
            {
                var go = GameObject.Find("Cable");
                if (go) cable = go.transform;
            }
            if (!khang) khang = FindAnyObjectByType<KhangController>();
            if (khang) _interactor = khang.GetComponent<KhangInteractor>();
        }

        void OnEnable() { KhangInteractor.InteractOverride += OnInteract; }
        void OnDisable() { KhangInteractor.InteractOverride -= OnInteract; }

        bool OnInteract()
        {
            if (IsCrossing || !HasHook || Time.time < _cooldownUntil) return false;
            if (InStartZone) { StartCoroutine(Cross(true)); return true; }
            if (InEndZone) { StartCoroutine(Cross(false)); return true; }
            return false;
        }

        void Update()
        {
            if (IsCrossing || !HasHook || Time.time < _cooldownUntil || !khang || !khang.IsGrounded) return;
            float h = KhangInput.Horizontal;
            var clock = LevelClock.Instance;
            if (InStartZone && (h > 0.1f || (clock && clock.Direction == TimeDirection.Forward)))
                StartCoroutine(Cross(true));
            else if (InEndZone && (h < -0.1f || (clock && clock.Direction == TimeDirection.Backward)))
                StartCoroutine(Cross(false));
        }

        IEnumerator Cross(bool forward)
        {
            IsCrossing = true;
            if (!_interactor && khang) _interactor = khang.GetComponent<KhangInteractor>();
            if (_interactor) _interactor.ExternalHoldPose = true;

            var cc = khang.GetComponent<CharacterController>();
            var anim = khang.GetComponentInChildren<KhangAnimator>(true);
            if (anim) anim.PlayCableSlide();
            khang.enabled = false;
            cc.enabled = false;

            Vector3 startPos = khang.transform.position;
            float targetX = forward ? landingX : hookPointX;
            Vector3 endPos = new Vector3(targetX, startPos.y, startPos.z);

            float cableY = cable ? cable.position.y : 2.75f;
            float cableZ = cable ? cable.position.z : 0f;
            float hookStartX = forward ? hookPointX : landingX;
            float hookEndX = forward ? landingX : hookPointX;

            Quaternion hookRot = forward
                ? Quaternion.Euler(hookOnCableEuler)
                : Quaternion.Euler(hookOnCableEuler.x, hookOnCableEuler.y + 180f, hookOnCableEuler.z);

            // Save hook's original local transform so bone-parented hooks snap right back into Khang's hand on landing
            Transform savedHookParent = requiredItem ? requiredItem.transform.parent : null;
            Vector3 savedHookLocalPos = requiredItem ? requiredItem.transform.localPosition : Vector3.zero;
            Quaternion savedHookLocalRot = requiredItem ? requiredItem.transform.localRotation : Quaternion.identity;

            // Sample actual curved LineRenderer if present so the hook follows the visible sagging cable accurately
            LineRenderer cableLine = cable ? cable.GetComponent<LineRenderer>() : null;
            Vector3[] linePts = null;
            if (cableLine && cableLine.positionCount >= 2)
            {
                linePts = new Vector3[cableLine.positionCount];
                cableLine.GetPositions(linePts);
                if (!cableLine.useWorldSpace)
                    for (int i = 0; i < linePts.Length; i++)
                        linePts[i] = cableLine.transform.TransformPoint(linePts[i]);
            }

            float u = 0f;
            while (u < 1f)
            {
                u = Mathf.Min(1f, u + Time.deltaTime / Mathf.Max(0.1f, crossDuration));
                float e = Mathf.SmoothStep(0f, 1f, u);
                float dip = Mathf.Sin(u * Mathf.PI) * sag;

                // Moc treo thang len tren day cap va truot ngang qua hem
                float hx = Mathf.Lerp(hookStartX, hookEndX, e);
                float sampleY = cableY - dip;
                float sampleZ = cableZ;
                if (linePts != null && SampleLineAtX(linePts, hx, out float ly, out float lz))
                {
                    sampleY = ly;
                    sampleZ = lz;
                }
                float hy = sampleY - hookDropFromCable;
                if (requiredItem)
                {
                    requiredItem.transform.position = new Vector3(hx, hy, sampleZ + hookBehindCableZ);
                    requiredItem.transform.rotation = hookRot;
                }

                // Khang treo ben duoi moc; chuyen muot tu mai -> treo dung can go -> dap xuong mai
                float rideEnvelope = Mathf.Sin(u * Mathf.PI); // 0 o 2 dau, 1 o giua
                float blend = Mathf.Clamp01(rideEnvelope * 2.2f);
                float hangY = hy - khangHangBelowHook;
                float handleX = hx + (forward ? khangHandleOffsetX : -khangHandleOffsetX);
                Vector3 kp = new Vector3(
                    Mathf.Lerp(Mathf.Lerp(startPos.x, endPos.x, e), handleX, blend),
                    Mathf.Lerp(startPos.y, hangY, blend),
                    Mathf.Lerp(startPos.z, sampleZ + hookBehindCableZ, blend)
                );
                khang.transform.position = kp;

                // Giu moc bam dung tren day (KhangInteractor da nhuong quyen vi ExternalHoldPose = true)
                yield return null;
            }

            // Restore hook right back into Khang's hand grip (fixes floating hook when parented to RightHand bone)
            if (requiredItem && savedHookParent)
            {
                if (requiredItem.transform.parent != savedHookParent)
                    requiredItem.transform.SetParent(savedHookParent, false);
                requiredItem.transform.localPosition = savedHookLocalPos;
                requiredItem.transform.localRotation = savedHookLocalRot;
            }

            khang.enabled = true;
            khang.Teleport(endPos);
            if (_interactor) _interactor.ExternalHoldPose = false;
            _cooldownUntil = Time.time + reenterCooldown;
            Crossings++;
            IsCrossing = false;
            GameLog.Info(forward ? "[Level1] Khang da qua hem bang day cap." : "[Level1] Khang da truot nguoc ve bo ben kia bang day cap.");
        }

        static bool SampleLineAtX(Vector3[] pts, float x, out float y, out float z)
        {
            y = 0f; z = 0f;
            if (pts == null || pts.Length < 2) return false;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1];
                float minX = Mathf.Min(a.x, b.x);
                float maxX = Mathf.Max(a.x, b.x);
                if (x >= minX && x <= maxX && Mathf.Abs(b.x - a.x) > 1e-4f)
                {
                    float t = Mathf.Clamp01((x - a.x) / (b.x - a.x));
                    y = Mathf.Lerp(a.y, b.y, t);
                    z = Mathf.Lerp(a.z, b.z, t);
                    return true;
                }
            }
            return false;
        }
    }
}
