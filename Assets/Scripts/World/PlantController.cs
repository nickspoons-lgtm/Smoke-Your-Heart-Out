using System.Collections;
using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed class PlantController : MonoBehaviour
    {
        public bool Harvested { get; private set; }
        public int Index { get; private set; }
        private Vector3 _baseScale;
        private float _phase;

        public static PlantController Create(Transform parent, Vector3 position, Material stem, Material leaf, Material bud, int index)
        {
            GameObject root = new($"Plant {index:0000}");
            root.transform.SetParent(parent);
            root.transform.position = position;
            float lean = (Mathf.PerlinNoise(index * .33f, 7.1f) - .5f) * 5f;
            root.transform.localRotation = Quaternion.Euler(lean, (index * 47) % 360, -lean * .55f);
            float width = .9f + Mathf.PerlinNoise(index * .17f, .4f) * .22f;
            float height = .88f + Mathf.PerlinNoise(index * .11f, 4.3f) * .3f;
            root.transform.localScale = new Vector3(width, height, width);

            root.AddComponent<MeshFilter>().sharedMesh = ProceduralArt.PlantMesh;
            MeshRenderer renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { stem, leaf, bud };
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;

            PlantController plant = root.AddComponent<PlantController>();
            plant.Index = index;
            plant._phase = index * .71f;
            plant._baseScale = root.transform.localScale;
            return plant;
        }

        public void SetAlreadyHarvested()
        {
            Harvested = true;
            gameObject.SetActive(false);
        }

        public void Harvest()
        {
            if (Harvested) return;
            Harvested = true;
            StartCoroutine(HarvestAnimation());
        }

        public void RecycleAt(Vector3 position, int sequence)
        {
            transform.position = position;
            float lean = (Mathf.PerlinNoise(sequence * .33f, 7.1f) - .5f) * 5f;
            transform.localRotation = Quaternion.Euler(lean, (sequence * 47) % 360, -lean * .55f);
            transform.localScale = _baseScale;
            Harvested = false;
            gameObject.SetActive(true);
        }

        private IEnumerator HarvestAnimation()
        {
            float t = 0f;
            Vector3 startPosition = transform.position;
            Vector3 target = GameManager.Instance != null && GameManager.Instance.Player != null
                ? GameManager.Instance.Player.View.position + GameManager.Instance.Player.View.forward * .45f + Vector3.down * .18f
                : startPosition + Vector3.up * 2f;
            bool burst = false;
            while (t < .42f)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / .42f);
                float yank = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p / .32f));
                float fly = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((p - .26f) / .74f));
                Vector3 lifted = startPosition + Vector3.up * (1.45f * yank);
                transform.position = Vector3.Lerp(lifted, target, fly * fly);
                transform.localScale = _baseScale * (1f + Mathf.Sin(p * Mathf.PI) * .5f) * Mathf.Lerp(1f, .28f, fly);
                transform.Rotate(Vector3.up, Time.deltaTime * (280f + p * 420f), Space.World);
                transform.Rotate(Vector3.right, Time.deltaTime * 150f * fly, Space.Self);
                if (!burst && p > .22f)
                {
                    burst = true;
                    if (JuiceSystem.Instance != null) JuiceSystem.Instance.LeafBurst(startPosition + Vector3.up * .8f, 24);
                }
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
