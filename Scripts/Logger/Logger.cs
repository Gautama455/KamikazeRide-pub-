using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Logger : MonoBehaviour
{
    [SerializeField] private int _maxRepeatBeforeForceLog = 1000;

    [SerializeField] private bool _cameraTracking = true;

    private string _fullLogFilePath;

    private string _currentMessage = "";
    private string _currentKey = "";
    private int _repeatCount = 0;
    private bool _isSpammingThisFrame = false;

    private void Awake()
    {
        if (FindObjectsByType<Logger>(FindObjectsSortMode.None).Length > 1)
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);

        SetupLogPath();
        CreateLogFile();
        Application.logMessageReceived += HandleUnityLog;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        string time = System.DateTime.Now.ToString("dd MMMM yyyy г. HH:mm:ss", new System.Globalization.CultureInfo("ru-RU"));
        string message = $"Сцена загружена: {scene.name} (path: {scene.path}) | BuildIndex: {scene.buildIndex}";

        File.AppendAllText(_fullLogFilePath, $"[{time}] {message}\n\n");
    }

    private void OnSceneUnloaded(Scene scene)
    {
        string time = System.DateTime.Now.ToString("dd MMMM yyyy г. HH:mm:ss", new System.Globalization.CultureInfo("ru-RU"));
        string message = $"Сцена выгружена: {scene.name} (path: {scene.path}) | BuildIndex: {scene.buildIndex}";

        File.AppendAllText(_fullLogFilePath, $"[{time}] {message}\n\n");
    }

    private void OnApplicationQuit()
    {
        string time = System.DateTime.Now.ToString("dd MMMM yyyy г. HH:mm:ss", new System.Globalization.CultureInfo("ru-RU"));

        if (!string.IsNullOrEmpty(_currentKey))
        {
            FlushCurrentSpam(time);
        }

        string message = $"Выход из игры";

        File.AppendAllText(_fullLogFilePath, $"[{time}] {message}\n\n");
    }

    private void SetupLogPath()
    {
        string folder = System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData) + "/TEAM39/Logs";

        Directory.CreateDirectory(folder);
        string fileName = $"Log_{System.DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt";
        _fullLogFilePath = Path.Combine(folder, fileName);
    }

    private void CreateLogFile()
    {
        string header = $@"LOG {System.DateTime.Now:F}
Версия игры: {Application.version}
Устройство: {SystemInfo.deviceName} / {SystemInfo.deviceType}
Сборка: {SystemInfo.processorModel} / {SystemInfo.graphicsDeviceName} / {Mathf.RoundToInt(SystemInfo.systemMemorySize / 1024f)} Gb
ОС: {SystemInfo.operatingSystem}
{'='.ToString().PadRight(80, '=')}

";

        File.WriteAllText(_fullLogFilePath, header);
    }

    private string GetShortStack(string stackTrace)
    {
        if (string.IsNullOrEmpty(stackTrace)) return "";
        foreach (string line in stackTrace.Split('\n'))
        {
            if (line.Contains(".cs:"))
            {
                int at = line.IndexOf("(at ");
                if (at >= 0)
                {
                    return line.Substring(at + 4).Replace(")", "").Trim();
                }
            }
        }
        return stackTrace.Split('\n')[0].Trim();
    }

    private void HandleUnityLog(string logString, string stackTrace, LogType type)
    {
        if (!_cameraTracking && !string.IsNullOrEmpty(stackTrace))
        {
            if (stackTrace.Contains("CamController.cs:") ||
     stackTrace.Contains("CamController:") ||
     stackTrace.Contains("CamController.<"))
            {
                return;
            }
        }

        string time = System.DateTime.Now.ToString("dd MMMM yyyy г. HH:mm:ss", new System.Globalization.CultureInfo("ru-RU"));
        string key = logString + "_|_" + type;

        // Формируем строку для вывода в файл 
        string stackInfo = "";
        if (type == LogType.Error || type == LogType.Exception)
        {
            string location = GetShortStack(stackTrace);
            if (!string.IsNullOrEmpty(location))
                stackInfo = $" ({location})";
        }

        string fullMessage = $"[{time}] {logString}{stackInfo}";

        // Если это то же сообщение, что и в прошлом кадре — увеличиваем счётчик
        if (key == _currentKey && !string.IsNullOrEmpty(_currentKey))
        {
            _repeatCount++;
            _isSpammingThisFrame = true;

            if (_repeatCount >= _maxRepeatBeforeForceLog)
                FlushCurrentSpam(time, true);

            return;
        }

        // Новое сообщение — сначала сбрасываем старое
        if (!string.IsNullOrEmpty(_currentKey))
            FlushCurrentSpam(time);

        // Сохраняем новое
        _currentMessage = fullMessage;
        _currentKey = key;
        _repeatCount = 1;
        _isSpammingThisFrame = true;
    }

    // Вызывается в конце кадра — проверяем, был ли спам в этом кадре
    private void LateUpdate()
    {
        if (!_isSpammingThisFrame && !string.IsNullOrEmpty(_currentKey))
        {
            // В этом кадре НЕ было повторяющегося сообщения → цепочка прервалась
            string time = System.DateTime.Now.ToString("dd MMMM yyyy г. HH:mm:ss", new System.Globalization.CultureInfo("ru-RU"));
            FlushCurrentSpam(time);
        }

        // Сбрасываем флаг для следующего кадра
        _isSpammingThisFrame = false;
    }

    private void FlushCurrentSpam(string time, bool forced = false)
    {
        if (string.IsNullOrEmpty(_currentKey)) return;

        string line = _currentMessage;

        if (_repeatCount > 1 || forced)
        {
            string suffix = _repeatCount == 2 ? " (повторялось 2 раза)" :
                           _repeatCount < 5 ? $" (повторялось {_repeatCount} раза)" :
                                            $" (повторялось {_repeatCount} раз)";
            line += suffix;
        }

        File.AppendAllText(_fullLogFilePath, line + "\n\n");

        _currentKey = "";
        _currentMessage = "";
        _repeatCount = 0;
    }

    //private void Test1()
    //{
    //    Debug.Log("Первый, обычный лог");
    //    Debug.Log("Сразу за ним второй, в этом же кадре");
    //    Debug.LogError("Лог с ошибкой, в этом же кадре");
    //}

    //private void Test2()
    //{
    //    Debug.LogError("Ошибка");
    //    Debug.Log("Сразу обычный лог");
    //    Debug.LogError("Снова ошибка, в этом же кадре");
    //}

    //private void Test3()
    //{
    //    Debug.LogError("Ошибка в одном кадре");
    //    Debug.LogError("Ошибка в одном кадре");
    //    Debug.LogError("Ошибка в одном кадре");
    //}

    //// === ТЕСТЫ ===
    //private void Update()
    //{
    //    if (Input.GetKeyDown(KeyCode.Alpha1))
    //        Test1();

    //    if (Input.GetKeyDown(KeyCode.Alpha2))
    //        Test2();

    //    if (Input.GetKeyDown(KeyCode.Alpha3))
    //        Test3();

    //    if (Input.GetKeyDown(KeyCode.LeftBracket))
    //        Instantiate(obj, Vector3.zero, Quaternion.identity);

    //    if (Input.GetKey(KeyCode.RightBracket))
    //        Instantiate(obj, Vector3.zero, Quaternion.identity);

    //    if (Input.GetKey(KeyCode.Quote))
    //        Debug.Log("Log!");

    //    if (Input.GetKeyDown(KeyCode.LeftArrow))
    //        SceneManager.LoadScene(0);

    //    if (Input.GetKeyDown(KeyCode.RightArrow))
    //        SceneManager.LoadScene(1);
    //}
}