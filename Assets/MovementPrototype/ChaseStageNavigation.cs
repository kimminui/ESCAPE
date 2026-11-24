using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Escape.MovementPrototype
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class ChaseStageNavigation : MonoBehaviour
    {
        [Tooltip("클리어 후 열 씬의 이름. 비워 두면 현재 스테이지를 다시 시작한다.")]
        [SerializeField] private string nextSceneName;
        [Tooltip("지정하면 씬을 다시 불러오지 않고 이 세션의 재시작 위치에서 다시 달린다.")]
        [SerializeField] private ChaseRunSession retrySession;

        private Button button;
        private int shownFrame;
        private bool waitingForSubmitRelease;
        private bool loading;

        private void Awake()
        {
            button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            shownFrame = Time.frameCount;
            waitingForSubmitRelease = true;
            loading = false;
            button.onClick.AddListener(LoadStage);
        }

        private void OnDisable()
        {
            button.onClick.RemoveListener(LoadStage);
        }

        private void LateUpdate()
        {
            EventSystem events = EventSystem.current;
            if (events == null || loading || Time.frameCount == shownFrame)
            {
                return;
            }

            if (waitingForSubmitRelease)
            {
                // 결과가 뜰 때 이미 누르고 있던 키가 다음 스테이지를 곧바로 열지 않도록 한다.
                InputSystemUIInputModule inputModule = events.currentInputModule as InputSystemUIInputModule;
                if (inputModule?.submit?.action?.IsPressed() == true)
                {
                    return;
                }

                waitingForSubmitRelease = false;
                button.Select();
            }
            else if (events.currentSelectedGameObject == null)
            {
                button.Select();
            }
        }

        private void LoadStage()
        {
            if (loading || Time.frameCount == shownFrame)
            {
                return;
            }

            if (retrySession != null)
            {
                // The panel that holds this button hides on restart, so the same frame cannot retry twice.
                retrySession.Retry();
                return;
            }

            loading = true;
            string destination = string.IsNullOrEmpty(nextSceneName) ? gameObject.scene.name : nextSceneName;
            SceneManager.LoadSceneAsync(destination);
        }
    }
}
