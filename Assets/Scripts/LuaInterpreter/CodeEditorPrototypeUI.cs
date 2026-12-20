using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CodeEditorPrototypeUI : MonoBehaviour
{
    [Header("UI 引用")]
    [SerializeField] private TMP_InputField codeInputField;
    [SerializeField] private Button runButton;
    [SerializeField] private TMP_Text consoleOutputText;

    private LuaSandboxRunner _runner;

    private void Awake()
    {
        _runner = new LuaSandboxRunner();

        if (runButton != null)
        {
            runButton.onClick.AddListener(OnClickRun);
        }

        // 预填一段测试代码，方便直接点运行
        /*if (codeInputField != null && string.IsNullOrEmpty(codeInputField.text))
        {
            codeInputField.text = "local delay = dh.ping()\nprint(\"当前延迟: \" .. delay .. \"ms\")";
        }*/
    }

    public void OnClickRun()
    {
        if (codeInputField == null || consoleOutputText == null) return;

        string code = codeInputField.text;
        var result = _runner.Execute(code);

        string finalOutput = result.Output;
        bool isOk = result.IsSuccess;

        if (LuaTaskManager.Instance != null)
        {
            var taskResult = LuaTaskManager.Instance.EvaluateCurrentRun(code, result);
            if (taskResult.HasValue)
            {
                finalOutput += "\n\n" + taskResult.Value.Feedback;
                isOk = isOk && taskResult.Value.IsPassed;
            }
        }

        consoleOutputText.color = isOk
            ? new Color(0.55f, 0.95f, 0.65f)
            : new Color(1f, 0.45f, 0.45f);
        consoleOutputText.text = finalOutput;
    }
}