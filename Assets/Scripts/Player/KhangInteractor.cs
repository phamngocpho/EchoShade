using System.Collections;
using UnityEngine;

namespace EchoShade
{
    /// <summary>
    /// Phim E: nhat vat gan nhat (cung lan) hoac dat vat dang cam xuong truoc mat Khang.
    /// Khi dung yen: cho animation Pickup_OneKnee toi frame tay cham dat (u = grabNormalizedTime) roi gan vao RightHand.
    /// Neu nguoi choi ngat giua chung (di / doi lan / nhay / thoat state Pickup): gan vat tuc thi len tay luon
    /// (khong hut vat tu xa, khong pha luong SimDriver). Rieng khi Respawn/OnDisable: huy khong gan.
    /// Chay sau KhangAnimator (order 50) de doc vi tri xuong tay phai moi nhat.
    /// </summary>
    [DefaultExecutionOrder(60)]
    [RequireComponent(typeof(KhangController))]
    public class KhangInteractor : MonoBehaviour
    {
        public float pickRadius = 1.3f;
        public Vector3 holdOffset = new Vector3(0f, 1.4f, 0f);
        public float placeDistance = 1.0f;

        [Header("Hand attachment & pickup sync")]
        public bool attachToRightHand = true;
        public bool usePickupAnimation = true;
        [Range(0.1f, 0.9f)] public float grabNormalizedTime = 0.48f;
        public float grabFallbackTimeout = 0.75f;
        [Tooltip("Offset cuc bo cua vat trong he toa do xuong RightHand (cong them gripLocalOffset cua tung vat).")]
        public Vector3 handLocalOffset = Vector3.zero;
        [Tooltip("Offset cuc bo cua vat be 2 tay (vd: Crate) theo diem giua 2 ban tay (X tu dao theo huong mat).")]
        public Vector3 twoHandCarryOffset = new Vector3(0.14f, 0.02f, 0f);
        [Tooltip("Giu do bam vat theo 2 ban tay va do nghieng nguc khi di/chay de thung khong bi do.")]
        public bool followHandsWhenCarrying = true;

        /// <summary>
        /// Cac he thong khac (vd: CableCrossing) co the "an" phim E truoc. Tra ve true = da xu ly.
        /// </summary>
        public static event System.Func<bool> InteractOverride;

        /// <summary>Khi true, he thong khac (vd: CableCrossing) dang tu dieu khien vi tri/goc vat cam.</summary>
        public bool ExternalHoldPose { get; set; }

        public HoldableItem Held { get; private set; }
        public bool IsPickingUp => _pickupRoutine != null;

        KhangController _khang;
        KhangAnimator _animator;
        Transform _rightHand;
        Coroutine _pickupRoutine;

        void Awake()
        {
            _khang = GetComponent<KhangController>();
            _animator = GetComponentInChildren<KhangAnimator>(true);
            var anim = GetComponentInChildren<Animator>();
            if (anim && anim.isHuman) _rightHand = anim.GetBoneTransform(HumanBodyBones.RightHand);
        }

        void Start()
        {
            var ph = PlayerHealth.Instance;
            if (ph) ph.OnRespawned += CancelPendingPickup;
        }

        void OnDestroy()
        {
            var ph = PlayerHealth.Instance;
            if (ph) ph.OnRespawned -= CancelPendingPickup;
        }

        void OnDisable() => CancelPendingPickup();

        void CancelPendingPickup()
        {
            if (_pickupRoutine != null) { StopCoroutine(_pickupRoutine); _pickupRoutine = null; }
        }

        void LateUpdate()
        {
            if (!Held || ExternalHoldPose || Held.transform.parent != transform) return;
            float f = _khang.Facing >= 0f ? 1f : -1f;

            if (Held.carryTwoHanded && followHandsWhenCarrying && _animator)
            {
                Transform lh = _animator.LeftHand;
                Transform rh = _animator.RightHand ? _animator.RightHand : _rightHand;
                if (lh && rh)
                {
                    Vector3 midWorld = (lh.position + rh.position) * 0.5f;
                    Vector3 fwd = new Vector3(_khang.Facing, 0f, 0f);
                    Vector3 targetWorld = midWorld + fwd * twoHandCarryOffset.x + Vector3.up * twoHandCarryOffset.y + Vector3.forward * twoHandCarryOffset.z;
                    Held.transform.position = targetWorld;

                    Vector3 handSide = lh.position - rh.position;
                    Vector3 up = Vector3.up;
                    if (handSide.sqrMagnitude > 0.0001f)
                    {
                        Vector3 side = handSide.normalized;
                        Vector3 rawUp = Vector3.Cross(side, fwd).normalized;
                        if (rawUp.y < 0f) rawUp = -rawUp;
                        up = Vector3.Slerp(Vector3.up, rawUp, 0.7f).normalized;
                    }
                    Vector3 tiltFwd = Vector3.ProjectOnPlane(fwd, up).normalized;
                    if (tiltFwd.sqrMagnitude > 0.0001f)
                        Held.transform.rotation = Quaternion.LookRotation(tiltFwd, up) * Quaternion.Euler(0f, -90f, 0f);
                    return;
                }
            }

            if (Held.attachToRightHand && _rightHand)
            {
                Quaternion rot = f >= 0f
                    ? Quaternion.Euler(Held.heldLocalEuler)
                    : Quaternion.Euler(Held.heldLocalEuler.x, Held.heldLocalEuler.y + 180f, Held.heldLocalEuler.z);
                Held.transform.rotation = rot;
                Vector3 gripOffset = rot * Held.heldLocalOffset;
                Held.transform.position = _rightHand.position - gripOffset;
            }
            else
            {
                Vector3 off = Held.carryTwoHanded ? twoHandCarryOffset : holdOffset;
                Held.transform.localPosition = new Vector3(off.x * f, off.y, off.z);
                Held.transform.localRotation = Quaternion.identity;
            }
        }

        void Update()
        {
            if (Time.timeScale == 0f || !KhangInput.Interact) return;
            if (InteractOverride != null)
                foreach (System.Func<bool> f in InteractOverride.GetInvocationList())
                    if (f()) return;
            if (IsPickingUp) return;
            if (Held) TryPlace();
            else TryPick();
        }

        public bool TryPick()
        {
            if (IsPickingUp || Held) return false;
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
            if (!best) return false;

            if (!_animator) _animator = GetComponentInChildren<KhangAnimator>(true);
            Transform hand = attachToRightHand && _animator ? _animator.RightHand : null;

            bool movingNow = Mathf.Abs(KhangInput.Horizontal) > 0.05f
                             || KhangInput.FarLane || KhangInput.NearLane || KhangInput.Jump
                             || (_khang && _khang.IsSwitchingLane);

            if (usePickupAnimation && _animator && hand && !movingNow)
            {
                _pickupRoutine = StartCoroutine(PickupRoutine(best, hand));
                return true;
            }

            AttachItem(best, hand);
            if (_animator) _animator.PlayPickup();
            return true;
        }

        void AttachItem(HoldableItem item, Transform hand)
        {
            if (Held || !item || !item.pickable || item.IsReturning || item.State == HoldableItem.ItemState.Held) return;
            if (item.carryTwoHanded)
            {
                Vector3 off = new Vector3(twoHandCarryOffset.x * _khang.Facing, twoHandCarryOffset.y, twoHandCarryOffset.z);
                item.PickUp(transform, off);
                Held = item;
                if (_animator) _animator.SetCarrying(true);
            }
            else
            {
                item.PickUp(hand ? hand : transform, hand ? handLocalOffset : holdOffset);
                Held = item;
            }
        }

        IEnumerator PickupRoutine(HoldableItem item, Transform hand)
        {
            _animator.PlayPickup();

            float elapsed = 0f;
            while (elapsed < grabFallbackTimeout)
            {
                if (!item || !item.pickable || item.IsReturning || item.State == HoldableItem.ItemState.Held)
                {
                    _pickupRoutine = null;
                    yield break;
                }

                // Player interrupted pickup (move / switch lane / jump / left Pickup state) => snap item to hand immediately
                bool interrupted = Mathf.Abs(KhangInput.Horizontal) > 0.05f
                                   || KhangInput.FarLane || KhangInput.NearLane || KhangInput.Jump
                                   || (_khang && (_khang.IsSwitchingLane || _khang.IsVaulting))
                                   || (elapsed > 0.15f && !_animator.IsInPickupState);

                if (interrupted || _animator.PickupNormalizedTime >= grabNormalizedTime)
                    break;

                elapsed += Time.deltaTime;
                yield return null;
            }

            AttachItem(item, hand);
            _pickupRoutine = null;
        }

        public void TryPlace()
        {
            Vector3 p = transform.position + new Vector3(_khang.Facing * placeDistance, 0f, 0f);
            if (_khang.clock) p.x = Mathf.Clamp(p.x, _khang.clock.levelStartX, _khang.clock.levelEndX);
            if (!Held) return;
            bool wasTwoHanded = Held.carryTwoHanded;
            Held.Place(p);
            Held = null;
            if (_animator && wasTwoHanded) _animator.PlayDrop();
        }
    }
}
