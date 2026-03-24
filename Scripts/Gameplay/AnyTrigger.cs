using UnityEngine;
using UnityEngine.Events;

namespace Gameplay
{
    public class AnyTrigger : MonoBehaviour
    {
        [SerializeField, HideIf("onExit", true), HideIf("anyCase", true)] bool onEnter = false;
        [SerializeField, HideIf("onEnter", true), HideIf("anyCase", true)] bool onExit = false;
        [SerializeField, HideIf("onEnter", true), HideIf("onExit", true)] bool anyCase = false;
        [SerializeField] GameObject _targetObject;
        [SerializeField] UnityEvent _involvedEvent;

        private void OnTriggerEnter(Collider collider)
        {
            if (collider.gameObject == _targetObject && (onEnter || anyCase))
            {
                _involvedEvent.Invoke();
            }
        }

        private void OnTriggerExit(Collider collider)
        {
            if (collider.gameObject == _targetObject && (onExit || anyCase))
            {
                _involvedEvent.Invoke();
            }
        }
    }
}