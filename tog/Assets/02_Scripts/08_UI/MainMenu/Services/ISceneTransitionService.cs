public interface ISceneTransitionService
{
    bool IsLoading { get; }
    bool TryLoadConfiguredScene();
    bool TryLoadScene(string sceneName);
}
