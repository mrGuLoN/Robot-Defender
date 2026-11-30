using UnityEngine;

public class JustFollow : MonoBehaviour
{
    [SerializeField] private Transform _target;
  

    // Update is called once per frame
    void Update()
    {
        transform.position = _target.position;
        transform.rotation = _target.rotation;
    }
}
