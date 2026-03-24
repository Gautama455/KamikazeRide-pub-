using Controller;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gameplay
{
    public class GameplayManager : MonoBehaviour
    {
        [SerializeField] CarController _carController;
        [SerializeField] CamController _camController;

        [SerializeField] GameObject _nextLevelMenu;
        [SerializeField] GameObject _pauseMenu;
        [SerializeField] GameObject _restartMenu;

        [SerializeField] AudioClip _timerTickSound;
        [SerializeField] AudioClip _timerTockSound;
        [SerializeField] AudioClip _explosionSound;

        [SerializeField] GameObject[] _wicks;

        [SerializeField] private int _explosionForce = 1;
        [SerializeField] private TextMeshProUGUI _timerText;
        [SerializeField] private float _totalSeconds = 300f;
        [SerializeField] private int _runningOutTime = 10;
        [SerializeField] private float _runningOutTimeDelay = 0.1f;

        private AudioSource _explosionAudioSource;
        private float _remainingTime;
        private bool _timeIsRunningOut = false;
        private bool _bombActivated = false;
        private ParticleSystem[] _explosionParticles;
        private GameObject _explosionLight;

        private void Start()
        {
            foreach (AudioSource audio in _carController.gameObject.GetComponentsInChildren<AudioSource>())
            {
                if (audio.clip == _explosionSound)
                    _explosionAudioSource = audio;

                _explosionLight = audio.GetComponentInChildren<Light>(true).gameObject;
            }

            _explosionParticles = _carController.gameObject.GetComponentsInChildren<ParticleSystem>();
            _remainingTime = _totalSeconds;
        }

        private void Update()
        {
            if (!_bombActivated)
                TimerCounter();
            GetInput();

            if (_timeIsRunningOut && !_bombActivated)
                TickingTimer();
        }

        private void GetInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (!_pauseMenu.activeSelf)
                {
                    OpenPanel(_pauseMenu);
                }
                else
                {
                    Resume();
                }
            }
        }

        private void TimerCounter()
        {
            if (_remainingTime > 0)
            {
                _remainingTime -= Time.deltaTime;
                if (_remainingTime < 0)
                    _remainingTime = 0;

                int minutes = Mathf.FloorToInt(_remainingTime / 60);
                int seconds = Mathf.FloorToInt(_remainingTime % 60);
                _timerText.text = string.Format("{0}:{1:00}", minutes, seconds);

                if (_remainingTime <= _runningOutTime && !_timeIsRunningOut)
                {
                    _timeIsRunningOut = true;
                }

                float normalizedTime = _remainingTime / _totalSeconds;

                foreach (GameObject wick in _wicks)
                {
                    wick.transform.localScale = new Vector3(wick.transform.localScale.x, Mathf.Lerp(0.1f, 1, normalizedTime), wick.transform.localScale.z);
                }
            }
            else
            {
                if (_timerText.text != "")
                {
                    EndGame();
                }
            }
        }

        private void TickingTimer()
        {
            float interval = _remainingTime > _runningOutTime / 2 ? _runningOutTimeDelay : _runningOutTimeDelay / 1.5f;

            if (_timerText.color != Color.red)
                _timerText.color = Color.red;

            _timerText.transform.localScale = Vector3.Lerp(0.85f * Vector3.one, 1.15f * Vector3.one, Mathf.Abs(Mathf.Sin(Time.time * (90 / 25))));

            if (Mathf.Floor(_remainingTime / interval) != Mathf.Floor((_remainingTime + Time.deltaTime) / interval))
            {
                if (_explosionAudioSource.clip == _timerTockSound)
                    _explosionAudioSource.clip = _timerTickSound;
                else
                    _explosionAudioSource.clip = _timerTockSound;

                _explosionAudioSource.Play();
            }
        }

        public void Resume()
        {
            Time.timeScale = 1;

            _pauseMenu.SetActive(false);
            _restartMenu.SetActive(false);
        }

        private void OpenPanel(GameObject panel)
        {
            Time.timeScale = 0;

            panel.SetActive(true);
        }

        public void LoadNextLevel()
        {
            if (SceneManager.GetActiveScene().buildIndex + 1 < SceneManager.sceneCountInBuildSettings)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
            }
            else
            {
                ExitToMainMenu();
            }
        }

        public void Restart()
        {
            Time.timeScale = 1;

            StopAllCoroutines();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ExitToMainMenu()
        {
            Time.timeScale = 1;

            SceneManager.LoadScene(0);
        }

        public void EndGame()
        {
            if (!_bombActivated)
                StartCoroutine(EndingGame());
        }

        private IEnumerator EndingGame()
        {
            _timerText.text = "";
            StartCoroutine(_carController.FullStop());
            _camController.ChangeFinishView();

            _bombActivated = true;

            yield return new WaitForSeconds(3);

            _explosionAudioSource.clip = _explosionSound;
            _explosionAudioSource.Play();

            for (int i = 1; i < 3; i++)
            {
                _explosionLight.SetActive(true);
                yield return new WaitForSeconds(0.05f);
                _explosionLight.SetActive(false);
                yield return new WaitForSeconds(0.1f);
            }

            yield return new WaitForSeconds(1.5f);

            Collider[] hits = Physics.OverlapSphere(_carController.transform.position, 300f);

            foreach (var hit in hits)
            {
                if (hit.TryGetComponent<Rigidbody>(out Rigidbody rb))
                {
                    rb.AddExplosionForce(_explosionForce, _carController.transform.position, 300f, 20, ForceMode.Impulse);
                }
            }

            foreach (ParticleSystem particle in _explosionParticles)
                particle.Play();

            _explosionLight.SetActive(true);

            yield return new WaitForSeconds(0.5f);

            _explosionLight.SetActive(false);

            if (_remainingTime > 0)
            {
                yield return new WaitForSeconds(6);
                OpenPanel(_nextLevelMenu);
            }
            else
            {
                yield return new WaitForSeconds(6);
                OpenPanel(_restartMenu);
            }
        }
    }
}