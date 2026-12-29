using UnityEngine;

// Список танков, доступных в ангаре. Новый танк: создать TankData и добавить сюда.
[CreateAssetMenu(menuName = "TANKS/Tank Roster")]
public class TankRoster : ScriptableObject
{
    public TankData[] tanks;

    private const string SaveKey = "SelectedTank";

    public int SelectedIndex
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(SaveKey, 1), 0, Mathf.Max(0, tanks.Length - 1));
        set => PlayerPrefs.SetInt(SaveKey, value);
    }

    public TankData Selected => tanks.Length > 0 ? tanks[SelectedIndex] : null;
}
