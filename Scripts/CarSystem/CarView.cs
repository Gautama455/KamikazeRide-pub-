using UnityEngine;

namespace Controller
{
    public class CarView : MonoBehaviour
    {
        [Header("Настройка фар")]
        [SerializeField] private bool _lightsIsOn = false;

        [SerializeField] private float _frontIntesity = 500;
        [SerializeField] private float _rearBrakeIntesity = 10;
        [SerializeField] private float _rearIntesity = 1;

        [Header("Объекты фар")]
        [SerializeField] private GameObject[] _forwardLights;
        [SerializeField] private GameObject[] _rearLights;

        [Header("Колёса и подвеска")]
        public Transform[] WheelTransforms;

        [SerializeField] private LineRenderer _frontWheelsAxis;
        [SerializeField] private LineRenderer _rearWheelsAxis;
        [SerializeField] private LineRenderer _camshaft;
        [SerializeField] private LineRenderer[] _suspensionSprings;

        private bool _isBraking = false;
        private bool _lightsActive = true;
        private Vector3[] _springsAttachmentPoints;

        private void Start()
        {
            _springsAttachmentPoints = new Vector3[4];

            for (int i = 0; i < WheelTransforms.Length; i++)
            {
                _springsAttachmentPoints[i] = WheelTransforms[i].transform.localPosition + new Vector3(i % 2 == 0 ? 0.25f : -0.25f, 0.65f, 0);
            }
        }

        private void Update()
        {
            if (_lightsActive != _lightsIsOn)
            {
                if (_lightsIsOn) LightOn(); else LightOff();
            }

            //Карданный вал

            _camshaft.SetPositions(new Vector3[2] { (WheelTransforms[0].transform.localPosition + WheelTransforms[1].transform.localPosition) / 2, (WheelTransforms[2].transform.localPosition + WheelTransforms[3].transform.localPosition) / 2 });

            //Оси

            _frontWheelsAxis.SetPositions(new Vector3[2] { WheelTransforms[0].transform.localPosition, WheelTransforms[1].transform.localPosition });
            _rearWheelsAxis.SetPositions(new Vector3[2] { WheelTransforms[2].transform.localPosition, WheelTransforms[3].transform.localPosition });

            //Пружины

            _suspensionSprings[0].SetPositions(new Vector3[2] { WheelTransforms[0].transform.localPosition + new Vector3(0.25f, 0, 0), _springsAttachmentPoints[0] });
            _suspensionSprings[1].SetPositions(new Vector3[2] { WheelTransforms[1].transform.localPosition + new Vector3(-0.25f, 0, 0), _springsAttachmentPoints[1] });
            _suspensionSprings[2].SetPositions(new Vector3[2] { WheelTransforms[2].transform.localPosition + new Vector3(0.25f, 0, 0), _springsAttachmentPoints[2] });
            _suspensionSprings[3].SetPositions(new Vector3[2] { WheelTransforms[3].transform.localPosition + new Vector3(-0.25f, 0, 0), _springsAttachmentPoints[3] });
        }

        public void LightOn()
        {
            foreach (GameObject light in _forwardLights) light.SetActive(true);
            foreach (GameObject light in _rearLights) { light.SetActive(true); light.GetComponent<Light>().intensity = light.GetComponent<Light>().type == LightType.Spot ? _frontIntesity : _frontIntesity / 10; }

            _lightsActive = true;
        }

        public void LightOff()
        {
            foreach (GameObject light in _forwardLights) light.SetActive(false);
            foreach (GameObject light in _rearLights) light.SetActive(false);

            _lightsActive = false;
        }

        public void BrakingRearLight()
        {
            if (_isBraking) return;

            foreach (GameObject light in _rearLights)
            {
                light.SetActive(true);
                light.GetComponent<Light>().intensity = _rearBrakeIntesity;
            }

            _isBraking = true;
        }

        public void ResetRearLight()
        {
            if (!_isBraking) return;

            foreach (GameObject light in _rearLights)
            {
                light.SetActive(_lightsIsOn);
                light.GetComponent<Light>().intensity = _rearIntesity;
            }

            _isBraking = false;
        }
    }
}