using TMPro;
using UnityEngine;

public class Timer : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _text;
    [SerializeField] private float _totalSeconds = 300f;
    [SerializeField] private int _runningOutTime = 20;

    private float _remainingTime;
    private bool _timeIsRunningOut = false;

    private void Start()
    {
        _remainingTime = _totalSeconds;
    }

    private void Update()
    {
        if (_remainingTime > 0)
        {
            _remainingTime -= Time.deltaTime;

            if (_remainingTime < 0)
                _remainingTime = 0;

            int minutes = Mathf.FloorToInt(_remainingTime / 60);
            int seconds = Mathf.FloorToInt(_remainingTime % 60);

            _text.text = string.Format("{0}:{1:00}", minutes, seconds);

            if (_remainingTime <= _runningOutTime && !_timeIsRunningOut)
            {
                Debug.Log($"Таймер: осталось {_runningOutTime} секунд");
                _timeIsRunningOut = true;
            }
        }
        else
        {
            if (_text.text != "")
            {
                _text.text = "";
                //_buttonsPanel.SetActive(true);
                Debug.Log("Таймер: время закончилось");
            }
        }
    }

    //public void ShowPanel()
    //{
    //    _buttonsPanel.SetActive(true);
    //}

    //public void HidePanel()
    //{
    //    _buttonsPanel.SetActive(false);
    //}

    //public void Restart()
    //{
    //    HidePanel();
    //    _remainingTime = _totalSeconds;
    //    _timeIsRunningOut = false;
    //}
}