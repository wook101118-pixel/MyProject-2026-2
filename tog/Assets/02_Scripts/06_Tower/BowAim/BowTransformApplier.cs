using UnityEngine;

public sealed class BowTransformApplier
{
    public void Apply(
        Transform bow,
        Transform projectileSpawnPoint,
        Vector2 orbitPosition,
        float angle,
        float bowRotationOffset,
        float projectileDirectionOffset,
        SpriteRenderer characterRenderer,
        SpriteRenderer bowRenderer,
        bool characterFacesLeft,
        bool flipCharacterXWhenFacingLeft,
        bool bowInFront,
        int frontSortingOrder,
        int backSortingOrder)
    {
        if (bow == null || projectileSpawnPoint == null)
        {
            return;
        }

        bow.localPosition = new Vector3(orbitPosition.x, orbitPosition.y, bow.localPosition.z);
        bow.localRotation = Quaternion.Euler(0f, 0f, angle + bowRotationOffset);

        projectileSpawnPoint.rotation = Quaternion.Euler(0f, 0f, angle + projectileDirectionOffset);

        if (characterRenderer != null)
        {
            characterRenderer.flipX = flipCharacterXWhenFacingLeft && characterFacesLeft;
        }

        if (bowRenderer != null)
        {
            // The orange limb/string relationship comes from rotation, never renderer mirroring.
            bowRenderer.flipX = false;
            bowRenderer.flipY = false;
            bowRenderer.sortingOrder = bowInFront ? frontSortingOrder : backSortingOrder;
        }
    }
}
