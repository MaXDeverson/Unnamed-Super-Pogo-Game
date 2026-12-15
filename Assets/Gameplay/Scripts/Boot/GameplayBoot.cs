using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

/// <summary>
/// Starts the gameplay scene.
/// </summary>
[DefaultExecutionOrder(-50)]
public class GameplayBoot : MonoBehaviour
{
    [Inject] private GameStateMachine _states;

    private void Start()
    {
        Initialize();
    }
    public void Initialize()
    {
        RunBoot().Forget();
    }


    async UniTask RunBoot()
    {
        _states.Enter<GameplayState>();
    }
}
