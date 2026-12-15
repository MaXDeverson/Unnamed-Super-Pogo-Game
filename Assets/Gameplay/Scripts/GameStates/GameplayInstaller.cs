using UnityEngine;
using Zenject;

/// <summary>
/// The states of the gameplay scene and the objects of the scene they work with. <see cref="GameplayBoot"/> enters the
/// first one.
/// </summary>
public class GameplayInstaller : MonoInstaller
{
    [SerializeField] private PogoController _pogo;
    [SerializeField] private SkeletonScatter _skeleton;
    [SerializeField] private LooseUI _looseUI;

    public override void InstallBindings()
    {
        Container.BindInstance(_pogo);
        Container.BindInstance(_skeleton);
        Container.BindInstance(_looseUI);

        Container.BindInterfacesAndSelfTo<GameStateMachine>().AsSingle();
        Container.Bind<GameplayState>().AsSingle();
        Container.Bind<LooseState>().AsSingle();
    }
}
