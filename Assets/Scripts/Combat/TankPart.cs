using UnityEngine;

public enum TankPartKind { Hull, Turret, LeftTrack, RightTrack }

// Вешать на деталь с коллайдером, чтобы попадание знало, куда пришлось.
public class TankPart : MonoBehaviour
{
    [SerializeField] private TankPartKind kind;
    public TankPartKind Kind => kind;
}
