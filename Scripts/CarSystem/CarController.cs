using System.Collections;
using TMPro;
using UnityEngine;

namespace Controller
{
    public class CarController : MonoBehaviour
    {
        private enum DriveTypes
        {
            FrontWheelDrive,
            AllWheelDrive,
            RearWheelDrive
        }

        [Header("Настройки управления")]
        [SerializeField] private KeyCode _movingForwardKey = KeyCode.W;
        [SerializeField] private KeyCode _brakeAndMovingBackwardsKey = KeyCode.S;
        [SerializeField] private KeyCode _turnRightKey = KeyCode.D;
        [SerializeField] private KeyCode _turnLeftKey = KeyCode.A;
        [SerializeField] private KeyCode _handBrakeKey = KeyCode.Space;

        [Header("Настройки двигателя и трансмиссии")]
        [SerializeField] private float _motorForсe = 10000;
        [SerializeField] private float _maximumSpeed = 120;
        [SerializeField] private float _throttleSmoothness = 2;
        [SerializeField] private float _brakeForсe = 20000;
        [SerializeField] private float _handBrakeForсe = 5000;
        [SerializeField] private float _changeGearMaximumVelocity = 1;
        [SerializeField] DriveTypes _carDrive = DriveTypes.AllWheelDrive;

        [Header("Настройки подвески")]
        [SerializeField] private float _maxSteeringAngle = 25;
        [SerializeField] private float _turnSmoothness = 1;
        [SerializeField] private float _handBrakeExtremumSlip = 1;
        [SerializeField] private float _minimumGrip = 1;
        [SerializeField] private float _maximumGrip = 2;
        [SerializeField] private float _loadSmoothness = 50;
        [SerializeField] private AnimationCurve _steeringCurve;

        [Header("Звуки")]
        [SerializeField] private AudioClip _engineSound;
        [SerializeField] private AudioClip _turboSound;
        [SerializeField] private AudioClip[] _tireSlippingSounds;
        [SerializeField] private AudioClip[] _crashSounds;
        [SerializeField] private float _tireSpeedDifferentThreshold;
        [SerializeField] private float _tireSlipMaximumSpeedVolume;
        [SerializeField] private float _turboMinimumSpeed = 60f;
        [SerializeField] float _engineMinimumIdleRevSoundCoefficient = 1f;
        [SerializeField] float _engineMaximumRevSoundCoefficient = 3f;

        [Header("Физические Колеса")]
        [SerializeField] private WheelCollider[] _wheelColliders;

        [SerializeField] private TextMeshProUGUI _debugText;

        private CarModel _carModel;
        private CarView _carView;

        private bool _reverseGear = false;
        private float _initialRearSidewaysExtremumSlip;
        private AudioSource[] _engineAudioSource;
        private AudioSource _tiresAudioSource;
        private AudioSource _crashAudioSource;
        private Rigidbody _carRigidbody;

        private float _1wheelLoad;
        private float _2wheelLoad;
        private float _3wheelLoad;
        private float _4wheelLoad;

        private float _smoothed1WheelLoad;
        private float _smoothed2WheelLoad;
        private float _smoothed3WheelLoad;
        private float _smoothed4WheelLoad;

        private void Awake()
        {
            _carModel = new CarModel();
            _carView = GetComponent<CarView>();
        }

        private void Start()
        {
            _engineAudioSource = GetComponents<AudioSource>();
            _tiresAudioSource = GetComponents<AudioSource>()[2];
            _crashAudioSource = GetComponents<AudioSource>()[3];
            _carRigidbody = GetComponent<Rigidbody>();

            _initialRearSidewaysExtremumSlip = _wheelColliders[3].sidewaysFriction.extremumSlip;

            if (_engineAudioSource.Length >= 2)
            {
                _engineAudioSource[0].clip = _engineSound;
                _engineAudioSource[0].loop = true;
                _engineAudioSource[0].volume = 0.25f;
                _engineAudioSource[0].pitch = 1f;
                _engineAudioSource[0].Play();

                _engineAudioSource[1].clip = _turboSound;
                _engineAudioSource[1].loop = true;
                _engineAudioSource[1].volume = 0f; _engineAudioSource[1].pitch = 1f;
                _engineAudioSource[1].Play();
            }
            else
            {
                Debug.LogWarning("На объекте машины меньше 2 AudioSource! Высокий звук двигателя не будет работать.");
            }
        }

        private void Update()
        {
            if (_carModel.Controllable)
                GetInput();

            UpdateDebug();
        }

        private void FixedUpdate()
        {
            HandleMotor();
            HandleBreak();
            HandleSteering();
            UpdateWheels();
            HandleSound();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_crashAudioSource.isPlaying &&
       _crashAudioSource.time < _crashAudioSource.clip.length * 0.35f)
                return;

            _crashAudioSource.clip = _crashSounds[Random.Range(0, _crashSounds.Length)];

            Vector3 hitDir = -_carRigidbody.linearVelocity.normalized;
            float perpendicularity = Mathf.Abs(Vector3.Dot(hitDir, collision.contacts[0].normal));
            float impulseMagnitude = collision.impulse.magnitude;
            float impactStrength = impulseMagnitude / 15000f;

            impactStrength = Mathf.Clamp01(impactStrength);
            impactStrength = Mathf.Pow(impactStrength, 1.3f);

            // Итоговая громкость
            float volume = perpendicularity * impactStrength;
            volume = Mathf.Lerp(0.25f, 1f, volume);

            _crashAudioSource.volume = volume;
            _crashAudioSource.Play();
        }

        private void GetInput()
        {
            float targetHorizontal = 0f;
            if (Input.GetKey(_turnRightKey)) targetHorizontal = 1f;
            if (Input.GetKey(_turnLeftKey)) targetHorizontal = -1f;

            _carModel.HorizontalInput = Mathf.MoveTowards(
                _carModel.HorizontalInput,
                targetHorizontal,
                Time.deltaTime * 1 / _turnSmoothness
            );

            float targetVertical = 0f;

            if (Input.GetKey(_movingForwardKey))
                targetVertical = 1f;

            if (Input.GetKey(_brakeAndMovingBackwardsKey)) targetVertical = -1f;

            _carModel.VerticalInput = Mathf.MoveTowards(
                _carModel.VerticalInput,
                targetVertical,
                Time.deltaTime * _throttleSmoothness
                );

            float targetSteeringAngle = _carModel.HorizontalInput * _maxSteeringAngle;

            _carModel.CurrenSteeringAngle = Mathf.Lerp(_carModel.CurrenSteeringAngle, targetSteeringAngle,
                Time.deltaTime * _carModel.TurnSmoothness);

            _carModel.HandBrakeActive = Input.GetKey(_handBrakeKey);

            if (Input.GetKeyDown(_brakeAndMovingBackwardsKey) && (Vector3.Dot(_carRigidbody.linearVelocity, transform.forward.normalized) + 1) * 3.6f <= _changeGearMaximumVelocity)
                _reverseGear = true;

            if (Input.GetKeyDown(_movingForwardKey) && (Vector3.Dot(_carRigidbody.linearVelocity, transform.forward.normalized) + 1) * 3.6f >= -_changeGearMaximumVelocity)
                _reverseGear = false;
        }

        private void HandleMotor()
        {
            float Torque = 0;

            //Вычисление момента

            if (_carRigidbody.linearVelocity.magnitude * 3.6f < _maximumSpeed && !_reverseGear)
            {
                Torque = Mathf.Clamp(_carModel.VerticalInput, 0, 1) * _motorForсe;
            }
            else if ((_carRigidbody.linearVelocity.magnitude * 3.6f < _maximumSpeed / 4 && _reverseGear))
            {
                Torque = Mathf.Clamp(_carModel.VerticalInput, -1, 0) * _motorForсe;
            }

            //Применение момента

            if (_carDrive == DriveTypes.FrontWheelDrive)
            {
                _wheelColliders[0].motorTorque = (Mathf.Abs((2 * Mathf.PI * _wheelColliders[0].radius) * _wheelColliders[0].rpm * 0.027f) < _maximumSpeed) ? Torque : 0;
                _wheelColliders[1].motorTorque = (Mathf.Abs((2 * Mathf.PI * _wheelColliders[1].radius) * _wheelColliders[1].rpm * 0.027f) < _maximumSpeed) ? Torque : 0;
            }
            else if (_carDrive == DriveTypes.AllWheelDrive)
            {
                _wheelColliders[0].motorTorque = (Mathf.Abs((2 * Mathf.PI * _wheelColliders[0].radius) * _wheelColliders[0].rpm * 0.027f) < _maximumSpeed) ? Torque : 0;
                _wheelColliders[1].motorTorque = (Mathf.Abs((2 * Mathf.PI * _wheelColliders[1].radius) * _wheelColliders[1].rpm * 0.027f) < _maximumSpeed) ? Torque : 0;
                _wheelColliders[2].motorTorque = (Mathf.Abs((2 * Mathf.PI * _wheelColliders[2].radius) * _wheelColliders[2].rpm * 0.027f) < _maximumSpeed) ? Torque : 0;
                _wheelColliders[3].motorTorque = (Mathf.Abs((2 * Mathf.PI * _wheelColliders[3].radius) * _wheelColliders[3].rpm * 0.027f) < _maximumSpeed) ? Torque : 0;
            }
            else if (_carDrive == DriveTypes.RearWheelDrive)
            {
                _wheelColliders[2].motorTorque = (Mathf.Abs((2 * Mathf.PI * _wheelColliders[2].radius) * _wheelColliders[2].rpm * 0.027f) < _maximumSpeed) ? Torque : 0;
                _wheelColliders[3].motorTorque = (Mathf.Abs((2 * Mathf.PI * _wheelColliders[3].radius) * _wheelColliders[3].rpm * 0.027f) < _maximumSpeed) ? Torque : 0;
            }
        }

        private void HandleBreak()
        {
            if (_carModel.HandBrakeActive)
            {
                //Торможение ручником

                _wheelColliders[2].motorTorque = 0;
                _wheelColliders[3].motorTorque = 0;

                _wheelColliders[2].brakeTorque = _handBrakeForсe;
                _wheelColliders[3].brakeTorque = _handBrakeForсe;

                WheelFrictionCurve extremumSlip = _wheelColliders[3].sidewaysFriction;
                extremumSlip.extremumSlip = _handBrakeExtremumSlip;
                _wheelColliders[2].sidewaysFriction = extremumSlip;
                _wheelColliders[3].sidewaysFriction = extremumSlip;
            }
            else if ((!_reverseGear && _carModel.VerticalInput < 0) || (_reverseGear && _carModel.VerticalInput > 0))
            {
                //Активное торможение

                _wheelColliders[0].brakeTorque = _wheelColliders[0].isGrounded ? Mathf.Abs(_carModel.VerticalInput) * _brakeForсe : 0;
                _wheelColliders[1].brakeTorque = _wheelColliders[1].isGrounded ? Mathf.Abs(_carModel.VerticalInput) * _brakeForсe : 0;
                _wheelColliders[2].brakeTorque = _wheelColliders[2].isGrounded ? Mathf.Abs(_carModel.VerticalInput) * _brakeForсe : 0;
                _wheelColliders[3].brakeTorque = _wheelColliders[3].isGrounded ? Mathf.Abs(_carModel.VerticalInput) * _brakeForсe : 0;

                _carView.BrakingRearLight();
            }
            else if (Mathf.Abs(_carModel.VerticalInput) < 0.01f && _carRigidbody.linearVelocity.magnitude * 3.6f < 20)
            {
                //Пассивное торможение

                _wheelColliders[0].brakeTorque = 0.75f * _brakeForсe;
                _wheelColliders[1].brakeTorque = 0.75f * _brakeForсe;
                _wheelColliders[2].brakeTorque = 0.75f * _brakeForсe;
                _wheelColliders[3].brakeTorque = 0.75f * _brakeForсe;

                _carView.BrakingRearLight();
            }
            else
            {
                //Очистка торможения

                _wheelColliders[0].brakeTorque = 0;
                _wheelColliders[1].brakeTorque = 0;
                _wheelColliders[2].brakeTorque = 0;
                _wheelColliders[3].brakeTorque = 0;

                WheelFrictionCurve rearExtremumSlip = _wheelColliders[2].sidewaysFriction;
                rearExtremumSlip.extremumSlip = _initialRearSidewaysExtremumSlip;
                _wheelColliders[2].sidewaysFriction = rearExtremumSlip;
                _wheelColliders[3].sidewaysFriction = rearExtremumSlip;

                _carView.ResetRearLight();
            }
        }

        private void HandleSteering()
        {
            float steeringPower = _steeringCurve.Evaluate(_carRigidbody.linearVelocity.magnitude * 3.6f);

            _wheelColliders[0].steerAngle = _carModel.CurrenSteeringAngle * steeringPower;
            _wheelColliders[1].steerAngle = _carModel.CurrenSteeringAngle * steeringPower;

            _1wheelLoad = (_wheelColliders[0].GetGroundHit(out WheelHit wheel1) ? wheel1.force / Physics.gravity.magnitude : 0f);
            _2wheelLoad = (_wheelColliders[1].GetGroundHit(out WheelHit wheel2) ? wheel2.force / Physics.gravity.magnitude : 0f);
            _3wheelLoad = (_wheelColliders[2].GetGroundHit(out WheelHit wheel3) ? wheel3.force / Physics.gravity.magnitude : 0f);
            _4wheelLoad = (_wheelColliders[3].GetGroundHit(out WheelHit wheel4) ? wheel4.force / Physics.gravity.magnitude : 0f);

            _smoothed1WheelLoad = Mathf.Lerp(_smoothed1WheelLoad, _1wheelLoad, Time.deltaTime * _loadSmoothness);
            _smoothed2WheelLoad = Mathf.Lerp(_smoothed2WheelLoad, _2wheelLoad, Time.deltaTime * _loadSmoothness);
            _smoothed3WheelLoad = Mathf.Lerp(_smoothed3WheelLoad, _3wheelLoad, Time.deltaTime * _loadSmoothness);
            _smoothed4WheelLoad = Mathf.Lerp(_smoothed4WheelLoad, _4wheelLoad, Time.deltaTime * _loadSmoothness);

            _1wheelLoad = _smoothed1WheelLoad;
            _2wheelLoad = _smoothed2WheelLoad;
            _3wheelLoad = _smoothed3WheelLoad;
            _4wheelLoad = _smoothed4WheelLoad;

            WheelFrictionCurve extremumSlip1 = _wheelColliders[0].sidewaysFriction;
            extremumSlip1.extremumSlip = Mathf.Lerp(_maximumGrip, _minimumGrip, _1wheelLoad / Mathf.Clamp01(_carRigidbody.mass / 4));
            _wheelColliders[0].sidewaysFriction = extremumSlip1;

            WheelFrictionCurve extremumSlip2 = _wheelColliders[0].sidewaysFriction;
            extremumSlip2.extremumSlip = Mathf.Lerp(_maximumGrip, _minimumGrip, _2wheelLoad / Mathf.Clamp01(_carRigidbody.mass / 4));
            _wheelColliders[1].sidewaysFriction = extremumSlip2;

            if (!_carModel.HandBrakeActive)
            {
                WheelFrictionCurve extremumSlip3 = _wheelColliders[2].sidewaysFriction;
                extremumSlip3.extremumSlip = Mathf.Lerp(_maximumGrip, _minimumGrip, _3wheelLoad / Mathf.Clamp01(_carRigidbody.mass / 4));
                _wheelColliders[2].sidewaysFriction = extremumSlip3;

                WheelFrictionCurve extremumSlip4 = _wheelColliders[3].sidewaysFriction;
                extremumSlip4.extremumSlip = Mathf.Lerp(_maximumGrip, _minimumGrip, _4wheelLoad / Mathf.Clamp01(_carRigidbody.mass / 4));
                _wheelColliders[3].sidewaysFriction = extremumSlip4;
            }
        }

        private void HandleSound()
        {
            // === Логика звука двигателя ===

            float currentSpeedKmh = _carRigidbody.linearVelocity.magnitude * 3.6f;
            bool isThrottleApplied = _reverseGear
    ? _carModel.VerticalInput < -0.01f
    : _carModel.VerticalInput > 0.01f;

            if (_engineAudioSource.Length < 2 || _engineSound == null || _turboSound == null)
                return;

            float blendT = Mathf.Clamp01((currentSpeedKmh - _turboMinimumSpeed) / (_maximumSpeed - _turboMinimumSpeed)) * 1;

            float smoothRate = isThrottleApplied ? 4f : 2f;
            _engineAudioSource[0].pitch = Mathf.MoveTowards(_engineAudioSource[0].pitch, Mathf.Lerp(_engineMinimumIdleRevSoundCoefficient, _engineMaximumRevSoundCoefficient, Mathf.Abs(((2 * Mathf.PI * (_wheelColliders[0].radius + _wheelColliders[1].radius + _wheelColliders[2].radius + _wheelColliders[3].radius) / 4) * (_wheelColliders[0].rpm + _wheelColliders[1].rpm + _wheelColliders[2].rpm + _wheelColliders[3].rpm) / 4) * 0.027f) / _maximumSpeed), Time.deltaTime * smoothRate);

            if (currentSpeedKmh > _maximumSpeed - 10)
            {
                blendT = 0.5f;
            }

            float turboVolume = 0f;

            if (currentSpeedKmh >= _turboMinimumSpeed)
            {
                if (isThrottleApplied)
                {
                    turboVolume = blendT;
                }
                else
                {
                    turboVolume = blendT * 0.5f;
                }
            }

            _engineAudioSource[1].volume = turboVolume;

            // === Логика звука шин ===

            float slipIntensity = 0f;

            float minLoad = Mathf.Min(_1wheelLoad, _2wheelLoad, _3wheelLoad, _4wheelLoad);
            float avgLoad = (_1wheelLoad + _2wheelLoad + _3wheelLoad + _4wheelLoad) / 4f;
            float normalLoad = _carRigidbody.mass / 4f;

            float loadBasedSlip = 1f - Mathf.Clamp01(minLoad / normalLoad);
            foreach (WheelCollider wheel in _wheelColliders)
            {
                if (wheel.GetGroundHit(out WheelHit hit))
                {
                    Vector3 localVel = transform.InverseTransformDirection(_carRigidbody.GetPointVelocity(hit.point));
                    float sidewaysSpeed = Mathf.Abs(localVel.x);
                    if (sidewaysSpeed > 1f)
                    {
                        float sidewaysFactor = Mathf.Clamp01(sidewaysSpeed / 10f); slipIntensity = Mathf.Max(slipIntensity, loadBasedSlip * sidewaysFactor);
                    }
                }
            }

            if (_carModel.HandBrakeActive)
            {
                slipIntensity = Mathf.Max(slipIntensity, 1);
            }

            float speedFactor = Mathf.Clamp01(currentSpeedKmh / _tireSlipMaximumSpeedVolume);
            _tiresAudioSource.volume = Mathf.Clamp(slipIntensity * speedFactor * 3f, 0, 0.5f);
            float normalizedAvgLoad = Mathf.Clamp01(avgLoad / normalLoad);
            _tiresAudioSource.pitch = Mathf.Lerp(0.8f, 1.5f, 1f - normalizedAvgLoad);

            foreach (WheelCollider wheel in _wheelColliders)
            {
                if (!wheel.GetGroundHit(out WheelHit hit)) return;

                if (slipIntensity > 0.1f)
                {
                    if (!_tiresAudioSource.isPlaying)
                    {
                        _tiresAudioSource.clip = _tireSlippingSounds[Random.Range(0, _tireSlippingSounds.Length)];
                        _tiresAudioSource.Play();
                    }
                }
            }
        }

        private void UpdateWheels()
        {
            for (int i = 0; i < _wheelColliders.Length; i++)
            {
                Vector3 pos;
                Quaternion rot;
                _wheelColliders[i].GetWorldPose(out pos, out rot);
                _carView.WheelTransforms[i].transform.position = pos;
                _carView.WheelTransforms[i].transform.rotation = rot;
            }
        }

        public IEnumerator FullStop()
        {
            float elapsedTime = 0;

            _reverseGear = false;

            while (elapsedTime < 5)
            {
                _carModel.VerticalInput = Mathf.MoveTowards(
                _carModel.VerticalInput,
                -1,
                Time.deltaTime * _throttleSmoothness);

                if (_carModel.HorizontalInput != 0)
                    _carModel.HorizontalInput = 0;

                if (_carModel.Controllable != false)
                    _carModel.Controllable = false;

                elapsedTime += Time.deltaTime;
                yield return null;
            }

            _carRigidbody.constraints = RigidbodyConstraints.FreezeAll;
            transform.localEulerAngles = new Vector3(0, transform.localEulerAngles.x, 0);
            foreach (MeshFilter mesh in GetComponentsInChildren<MeshFilter>()) { mesh.mesh = null; }
            foreach (Light light in GetComponentsInChildren<Light>()) { light.enabled = false; }
            foreach (LineRenderer line in GetComponentsInChildren<LineRenderer>()) { line.enabled = false; }
        }

        private void UpdateDebug()
        {
            if (_debugText != null)
                _debugText.text =
                $@"VerticalInput = {_carModel.VerticalInput}
        HorizontalInput = {_carModel.HorizontalInput}
        ReverseGear = {_reverseGear}
        HandBrake = {_carModel.HandBrakeActive}

        CurrentSpeed = {_carRigidbody.linearVelocity.magnitude * 3.6f:F2}
        WheelSpeed = {Mathf.Abs(((2 * Mathf.PI * (_wheelColliders[0].radius + _wheelColliders[1].radius + _wheelColliders[2].radius + _wheelColliders[3].radius) / 4) * (_wheelColliders[0].rpm + _wheelColliders[1].rpm + _wheelColliders[2].rpm + _wheelColliders[3].rpm) / 4) * 0.027f)}

        1WheelLoad = {_1wheelLoad}
        2WheelLoad = {_2wheelLoad}
        3WheelLoad = {_3wheelLoad}
        4WheelLoad = {_4wheelLoad}
        ";
        }
    }
}