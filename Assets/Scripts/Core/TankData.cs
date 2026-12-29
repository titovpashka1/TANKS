using UnityEngine;

// Карточка танка для ангара. Характеристики берутся из самого префаба, чтобы не хранить их дважды.
[CreateAssetMenu(menuName = "TANKS/Tank Data")]
public class TankData : ScriptableObject
{
    public string tankName;
    public string tankClass;
    [TextArea] public string description;
    public GameObject prefab;
}
