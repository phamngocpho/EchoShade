using UnityEngine;

namespace EchoShade
{
    /// <summary>
    /// Phim E: nhat vat gan nhat (cung lan) hoac dat vat dang cam xuong truoc mat Khang.
    /// Chay sau KhangAnimator (order 50) de doc vi tri xuong tay phai moi nhat.
    /// </summary>
    [DefaultExecutionOrder(60)]
    [RequireComponent(typeof(KhangController))]
    public class KhangInteractor : MonoBehaviour
    {
        public float pickRadius = 1.3f;
        public Vector3 holdOffset = new Vector3(0f, 1.4f, 0f);
        public float placeDistance = 1.0f;

        /// <summary>
        /// Cac he thong khac (vd: CableCrossing) co the "an" phim E truoc. Tra ve true = da xu ly.
        /// </summary>
        public static event System.Func<bool> InteractOverride;

        /// <summary>Khi true, he thong khac (vd: CableCrossing) dang tu dieu khien vi tri/goc vat cam.</summary>
        public bool ExternalHoldPose { get; set; }

        public HoldableItem Held { get; private set; }
        KhangController _khang;
        Transform _rightHand;

        void Awake()
        {
            _khang = GetComponent<KhangController>();
            var anim = GetComponentInChildren<Animator>();
            if (anim && anim.isHuman) _rightHand = anim.GetBoneTransform(HumanBodyBones.RightHand);
        }

        void LateUpdate()
        {
            if (!Held || ExternalHoldPose || Held.transform.parent != transform) return;
            float f = _khang.Facing >= 0f ? 1f : -1f;
            if (Held.attachToRightHand && _rightHand)
            {
                // Giu nguyen parent la Khang de khong bi meo scale boi xuong rig,
                // chi dat vi tri/goc world theo long ban tay phai.
                Quaternion rot = f >= 0f
                    ? Quaternion.Euler(Held.heldLocalEuler)
                    : Quaternion.Euler(Held.heldLocalEuler.x, Held.heldLocalEuler.y + 180f, Held.heldLocalEuler.z);
                Held.transform.rotation = rot;
                Vector3 gripOffset = rot * Held.heldLocalOffset;
                Held.transform.position = _rightHand.position - gripOffset;
            }
            else
            {
                // Vat dang cam nam ben hong / tay Khang (mac dinh cho thung go), doi ben theo huong mat.
                Held.transform.localPosition = new Vector3(holdOffset.x * f, holdOffset.y, holdOffset.z);
                Held.transform.localRotation = Quaternion.identity;
            }
        }

        void Update()
        {
            if (Time.timeScale == 0f || !KhangInput.Interact) return;
            if (InteractOverride != null)
                foreach (System.Func<bool> f in InteractOverride.GetInvocationList())
                    if (f()) return;
            if (Held) TryPlace();
            else TryPick();
        }

        public bool TryPick()
        {
            HoldableItem best = null;
            float bestD = float.MaxValue;
            foreach (var item in HoldableItem.All)
            {
                if (!item || !item.pickable || item.IsReturning || item.State == HoldableItem.ItemState.Held) continue;
                Vector3 d = item.transform.position - transform.position;
                if (Mathf.Abs(d.z) > 0.8f) continue; // chi nhat vat cung lan
                if (Mathf.Abs(d.y) > 2f) continue; // vat treo tren cao (vd: trong cang may) khong voi toi
                d.y = 0f;
                float dist = d.magnitude;
                if (dist <= pickRadius && dist < bestD) { best = item; bestD = dist; }
            }
            if (best)
            {
                best.PickUp(transform, holdOffset);
                Held = best;
                return true;
            }
            return false;
        }

        public void TryPlace()
        {
            Vector3 p = transform.position + new Vector3(_khang.Facing * placeDistance, 0f, 0f);
            if (_khang.clock) p.x = Mathf.Clamp(p.x, _khang.clock.levelStartX, _khang.clock.levelEndX);
            if (!Held) return;
            Held.Place(p);
            Held = null;
        }
    }
}
