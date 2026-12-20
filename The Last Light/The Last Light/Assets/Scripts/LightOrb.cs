using UnityEngine;

public class LightOrb : MonoBehaviour
{
    public int energyAmount = 1;

    public PuzzleBase lightPuzzle;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        PlayerEnergy playerEnergy =
            other.GetComponent<PlayerEnergy>();

        PlayerController playerController =
            other.GetComponent<PlayerController>();

        if (playerEnergy == null ||
            playerController == null ||
            !playerController.enabled ||
            lightPuzzle == null)
            return;

        // Oyuncunun hareketini durdur
        playerController.enabled = false;

        Rigidbody rb = other.GetComponent<Rigidbody>();

        if (rb != null)
            rb.linearVelocity = Vector3.zero;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Bulmacayý baþlat
        lightPuzzle.OpenPuzzle(success =>
        {
            if (success)
            {
                playerEnergy.AddEnergy(energyAmount);

                Destroy(gameObject);
            }

            // Oyuncu kontrolünü geri ver
            playerController.enabled = true;

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        });
    }
}