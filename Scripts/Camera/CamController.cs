using UnityEngine;

namespace Controller
{
    public class CamController : MonoBehaviour
    {
        [Header("Настройки динамичного отдаления камеры")]
        [SerializeField] private float _highSpeedFOV = 120;
        [SerializeField] private float _minimumSpeed = 80;
        [SerializeField] private float _targetHighSpeed = 100;

        [Header("Ссылка GameObject машины")]
        [SerializeField] private GameObject _carObj;

        [Tooltip("Положение камеры относительно игрока")]
        [SerializeField] private Vector3 _camOffset = new Vector3(0, 8f, -12f);
        [SerializeField] private float _camHeightOffset = 1.5f;
        [SerializeField] private bool _firstViewMode = false;

        private float _initialFOV;
        private Camera _cam;
        private Rigidbody _carRigidbody;
        private Vector3 _carVelocity;
        private float _camSmoothTime;
        private float _logTimer = 0;
        private bool _isFinishView = false;
        private Vector3 _finishViewPosition;

        private void Start()
        {
            _carRigidbody = _carObj.GetComponentInParent<Rigidbody>();
            _cam = GetComponentInChildren<Camera>();
            _initialFOV = _cam.fieldOfView;

            if (_cam == null)
            {
                Debug.LogError("Camera not found!");
            }
            else
            {
                Debug.Log("Камера подключена!");
            }

            UpdateInfoLog();
        }

        private void FixedUpdate()
        {
            _carVelocity = _carRigidbody.linearVelocity * 3.6f;
            float t = Mathf.InverseLerp(_minimumSpeed, _targetHighSpeed, _carVelocity.magnitude);
            ChangeCameraFOV(t);
            ChangeCameraSmoothTime();

            if (_isFinishView)
            {
                SmoothCameraMoving(_finishViewPosition);
                CameraLooking();
                return;
            }

            if (_carObj != null)
            {
                Vector3 targetPosition =
                    _carObj.transform.position + _carObj.transform.rotation * _camOffset;
                SmoothCameraMoving(targetPosition);
            }

            if (!_firstViewMode && _carObj != null)
                CameraLooking();

            _logTimer += Time.fixedDeltaTime;
            if (_logTimer >= 10)
                UpdateInfoLog();
        }


        private void ChangeCameraFOV(float t)
        {
            _cam.fieldOfView = Mathf.Lerp(_initialFOV, _highSpeedFOV, t);
        }

        private void ChangeCameraSmoothTime()
        {
            _camSmoothTime = Mathf.Lerp(0.075f, 0.05f, _carVelocity.magnitude / _targetHighSpeed);
        }

        private void SmoothCameraMoving(Vector3 targetPosition)
        {
            Vector3 zero = Vector3.zero;

            _cam.transform.position = Vector3.SmoothDamp(
            _cam.transform.position,
            targetPosition,
            ref zero,
            _camSmoothTime
        );
        }

        private void CameraLooking()
        {
            Vector3 lookAtPoint = _carObj.transform.position + Vector3.up * _camHeightOffset;
            Quaternion targetRotation = Quaternion.LookRotation(lookAtPoint - _cam.transform.position);
            _cam.transform.rotation = Quaternion.Slerp(
                _cam.transform.rotation,
                targetRotation,
                Time.deltaTime * 5f
            );
        }

        public void ChangeFinishView()
        {
            _isFinishView = true;
            _finishViewPosition = _carObj.transform.position + new Vector3(-200f, 200f, -200f);

            //_camSmoothTime = 0.5f;
        }


        private void UpdateInfoLog()
        {
            Debug.Log($"Камера(Скорость = {_carVelocity.magnitude}, FOV = {_cam.fieldOfView})");
            _logTimer = 0;
        }

        private void OnApplicationQuit()
        {
            UpdateInfoLog();
        }
    }
}