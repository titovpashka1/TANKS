using UnityEngine;

// Вешать на пустой объект в сцене боя. Ставит на поле танк, выбранный в ангаре.
[DefaultExecutionOrder(-100)] // раньше камеры и интерфейса
public class BattleManager : MonoBehaviour
{
    [SerializeField] private TankRoster roster;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private TankCamera tankCamera;

    private void Awake()
    {
        if (roster == null || roster.Selected == null || roster.Selected.prefab == null || spawnPoint == null || tankCamera == null)
        {
            Debug.LogError("BattleManager: не заполнены поля или в списке танков пусто", this);
            return;
        }

        GameObject player = Instantiate(roster.Selected.prefab, spawnPoint.position, spawnPoint.rotation);
        player.name = "Player";
        tankCamera.SetTarget(player.GetComponent<TankTurret>());
    }

    private void Start() => DynamicGI.UpdateEnvironment(); // отражения неба без запекания света
}
