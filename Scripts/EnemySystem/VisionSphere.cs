using UnityEngine;
using Controller;

namespace Controller 
{
    public class VisionSphere : MonoBehaviour
    {
        private Enemy _enemy;
        
        private void Start() => _enemy = GetComponentInParent<Enemy>();
        
        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<CarController>() != null) _enemy.Activate();
        }
        
        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<CarController>() != null) _enemy.Deactivate();
        }
    }
}
