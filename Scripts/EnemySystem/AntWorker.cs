using UnityEngine;

namespace Controller
{
    public class AntWorker : Enemy
    {
        [Header("Параметры движения по кругу")]
        [SerializeField] private Transform _centerPoint;
        [SerializeField] private float _movementSpeed = 1f;

        private float _angle = 0f;
        private float _initialRadius;
        private Vector3 _previousPosition;

        protected new void Start()
        {
            base.Start();
            _initialRadius = Vector3.Distance(transform.position, _centerPoint.position);
            _previousPosition = transform.position;
        }

        private void Update()
        {
            if (_isActive == false) MoveOnCircle();
        }

        private void MoveOnCircle()
        {
            _angle += _movementSpeed * Time.deltaTime;

            Vector3 offset = new Vector3(
                Mathf.Cos(_angle) * _initialRadius,
                0,
                Mathf.Sin(_angle) * _initialRadius
            );

            transform.position = _centerPoint.position + offset;

            Vector3 direction = (transform.position - _previousPosition).normalized;
            _previousPosition = transform.position;
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }
}
