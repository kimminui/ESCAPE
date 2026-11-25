using System;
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

        private Button button;
        private Action stageAction;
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

        /// <summary>Intake 결과 버튼이 씬을 바꾸는 대신 현재 코스의 동작을 실행하도록 설정한다.</summary>
        /// <param name="action">버튼이 실행할 동작. <c>null</c>이면 씬 이동을 사용한다.</param>
        internal void SetStageAction(Action action)
        {
            stageAction = action;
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

            loading = true;
            if (stageAction != null)
            {
                stageAction.Invoke();
                return;
            }

            string destination = string.IsNullOrEmpty(nextSceneName) ? gameObject.scene.name : nextSceneName;
            SceneManager.LoadSceneAsync(destination);
        }
    }
}
