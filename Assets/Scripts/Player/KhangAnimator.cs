using UnityEngine;

namespace EchoShade
{
    /// <summary>
    /// Noi model 3D cua Khang (Meshy, da rig) voi KhangController.
    ///  - Tham so Animator "Speed" = toc do ngang thuc te cua Khang (don vi/giay), do tu thay doi vi tri X.
    ///  - Idle (< walkThreshold): dung yen => thoi gian man dung => tu the dung yen (state Idle co speed 0).
    ///  - Walk / Run: toc do phat clip ty le voi toc do di de chan khong bi truot.
    ///  - Quay mat theo huong di (+X / -X) cho goc nhin ngang 2.5D. Di sang trai (tua nguoc) => quay mat sang trai.
    ///  - Dich chuyen tuc thi (hoi sinh, teleport) khong tinh la chay.
    /// Chi la phan hinh anh: khong dong vao collider, CharacterController hay logic thoi gian.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class KhangAnimator : MonoBehaviour
    {
        public KhangController khang;
        public Animator animator;
        [Tooltip("Pivot de xoay mat (dat o chan Khang).")]
        public Transform pivot;

        [Tooltip("Toc do di (don vi/giay) ung voi clip Walk phat 1x.")]
        public float walkAnimSpeedAt = 2.8f;
        [Tooltip("Toc do di (don vi/giay) ung voi clip Run phat 1x.")]
        public float runAnimSpeedAt = 5f;
        public float runThreshold = 3.5f;
        public float turnSpeed = 900f;
        [Tooltip(">= 0: ep gia tri Speed (de test / chup man hinh).")]
        public float debugSpeedOverride = -1f;

        public float Speed { get; private set; }
        public Transform RightHand => _rightHand ? _rightHand : (_rightHand = animator ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null);
        public Transform LeftHand => _leftHand ? _leftHand : (_leftHand = animator ? animator.GetBoneTransform(HumanBodyBones.LeftHand) : null);
        public Transform Chest => _chest ? _chest : (_chest = animator ? animator.GetBoneTransform(HumanBodyBones.Chest) : null);
        public bool IsInActionState => animator && animator.isActiveAndEnabled &&
            (IsStateOrNext(PickupStateId) || IsStateOrNext(CableSlideStateId));
        public bool IsInPickupState => animator && animator.isActiveAndEnabled && IsStateOrNext(PickupStateId);
        public float PickupNormalizedTime => animator && animator.isActiveAndEnabled &&
            animator.GetCurrentAnimatorStateInfo(0).shortNameHash == PickupStateId
            ? animator.GetCurrentAnimatorStateInfo(0).normalizedTime : 0f;

        bool IsStateOrNext(int hash) =>
            animator.GetCurrentAnimatorStateInfo(0).shortNameHash == hash
            || (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).shortNameHash == hash);

        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int PickupId = Animator.StringToHash("Pickup");
        static readonly int PickupStateId = Animator.StringToHash("Pickup");
        static readonly int CableSlideId = Animator.StringToHash("CableSlide");
        static readonly int CableSlideStateId = Animator.StringToHash("CableSlide");
        static readonly int IsCarryingId = Animator.StringToHash("IsCarrying");
        static readonly int DropId = Animator.StringToHash("Drop");
        static readonly int DropStateId = Animator.StringToHash("Drop");
        Vector3 _last;
        float _yaw = 90f;
        Transform _rightHand;
        Transform _leftHand;
        Transform _chest;
        int _carryLayerIdx = -1;
        bool _isCarrying;
        float _carryWeight;
        float _dropHoldUntil = -1f;

        /// <summary>Trigger the one-knee pickup animation.</summary>
        public void PlayPickup()
        {
            if (!animator || !animator.isActiveAndEnabled) return;
            animator.ResetTrigger(PickupId);
            animator.SetTrigger(PickupId);
            animator.speed = 1f;
        }

        /// <summary>Trigger the zipline cable-slide + hop landing animation.</summary>
        public void PlayCableSlide()
        {
            if (!animator || !animator.isActiveAndEnabled) return;
            animator.ResetTrigger(CableSlideId);
            animator.SetTrigger(CableSlideId);
            animator.speed = 1f;
        }

        /// <summary>Toggle the Upper Body 2-handed carry layer (legs keep Walk/Run freely).</summary>
        public void SetCarrying(bool carrying)
        {
            _isCarrying = carrying;
            if (!animator || !animator.isActiveAndEnabled) return;
            animator.SetBool(IsCarryingId, carrying);
        }

        /// <summary>Trigger quick 2-handed drop animation on the Upper Body carry layer.</summary>
        public void PlayDrop()
        {
            _isCarrying = false;
            _dropHoldUntil = Time.time + 0.55f;
            if (!animator || !animator.isActiveAndEnabled) return;
            animator.SetBool(IsCarryingId, false);
            animator.ResetTrigger(DropId);
            animator.SetTrigger(DropId);
        }

        void Awake()
        {
            if (!khang) khang = GetComponentInParent<KhangController>();
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (!pivot) pivot = transform;
            _last = khang ? khang.transform.position : transform.position;
            if (animator)
            {
                animator.applyRootMotion = false;
                _carryLayerIdx = animator.GetLayerIndex("CarryLayer");
            }
        }

        void LateUpdate()
        {
            if (!khang || !animator) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return; // tam dung (Esc)

            Vector3 p = khang.transform.position;
            float raw = Mathf.Abs(p.x - _last.x) / dt;
            _last = p;
            if (raw > 20f) raw = 0f; // teleport / hoi sinh
            Speed = Mathf.Lerp(Speed, raw, 1f - Mathf.Exp(-15f * dt));
            if (Speed < 0.02f) Speed = 0f;
            if (debugSpeedOverride >= 0f) Speed = debugSpeedOverride;

            animator.SetFloat(SpeedId, Speed);
            if (IsInActionState)
            {
                animator.speed = 1f;
            }
            else
            {
                float rate = Speed >= runThreshold ? Speed / runAnimSpeedAt : Speed / walkAnimSpeedAt;
                animator.speed = Speed < 0.05f ? 1f : Mathf.Clamp(rate, 0.4f, 2.5f);
            }

            float targetYaw = khang.Facing >= 0f ? 90f : -90f;
            _yaw = Mathf.MoveTowardsAngle(_yaw, targetYaw, turnSpeed * dt);
            pivot.localRotation = Quaternion.Euler(0f, _yaw, 0f);

            // Smoothly blend Upper Body CarryLayer (0 = normal, 1 = holding crate or finishing quick drop)
            if (_carryLayerIdx >= 0 && _carryLayerIdx < animator.layerCount)
            {
                bool inDrop = animator.GetCurrentAnimatorStateInfo(_carryLayerIdx).shortNameHash == DropStateId
                              || (animator.IsInTransition(_carryLayerIdx) && animator.GetNextAnimatorStateInfo(_carryLayerIdx).shortNameHash == DropStateId);
                bool activeCarry = (_isCarrying || inDrop || Time.time < _dropHoldUntil) && !IsInActionState;
                float targetW = activeCarry ? 1f : 0f;
                _carryWeight = Mathf.Lerp(_carryWeight, targetW, 1f - Mathf.Exp(-14f * dt));
                if (_carryWeight < 0.005f && targetW == 0f) _carryWeight = 0f;
                animator.SetLayerWeight(_carryLayerIdx, _carryWeight);
            }
        }
    }
}
