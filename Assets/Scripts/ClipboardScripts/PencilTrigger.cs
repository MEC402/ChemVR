using UnityEngine;

public class PencilTrigger : MonoBehaviour
{

    [SerializeField] private ClipboardOption option;

    private void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("Pencil"))
        {
            option.Select();
        }
        else
            return;
    }


}
