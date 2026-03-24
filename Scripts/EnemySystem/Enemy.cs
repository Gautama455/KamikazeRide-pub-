using UnityEngine;

namespace Controller
{
    public abstract class Enemy : MonoBehaviour
    {
        protected bool _isActive;
        protected Animator _animator;

        protected readonly int IsActiveHash = Animator.StringToHash("isActive");

        protected void Start()
        {
            _isActive = false; 
            _animator = GetComponent<Animator>();
        }

        public virtual void Activate() {_isActive = true; _animator.SetBool(IsActiveHash, _isActive); }
        public virtual void Deactivate() { _isActive = false; _animator.SetBool(IsActiveHash, _isActive); }
    }
}