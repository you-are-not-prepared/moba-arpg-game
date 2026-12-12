using System.Collections.Generic;
using UnityEngine;

namespace Moba
{
    // Nyx's Ambush: her body dims while the next hit is an ambush. Visual only, so it also runs on game-server clients,
    // where the state comes from the server (NetworkUnit). Added by HeroDefinition.ApplyTo.
    [RequireComponent(typeof(Unit))]
    public class AmbushDim : MonoBehaviour, IVisualOnly
    {
        // Shadowy rather than darker: most of the colour goes grey, then it darkens (a dark pink would read as red).
        const float Saturation = 0.25f;
        const float Brightness = 0.7f;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        Unit _unit;
        readonly List<Renderer> _body = new();
        MaterialPropertyBlock _block;
        bool _readyFromServer;
        bool _dimmed;

        void Awake() => _unit = GetComponent<Unit>();

        // The body is what the hero has when the match starts; rings and effects added later stay as they are.
        void Start()
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                if (r is MeshRenderer || r is SkinnedMeshRenderer) _body.Add(r);
        }

        public static void SetFromServer(Unit unit, bool ready)
        {
            if (unit != null && unit.TryGetComponent(out AmbushDim dim)) dim._readyFromServer = ready;
        }

        void LateUpdate()
        {
            bool ready = Net.NetSession.IsRemoteClient ? _readyFromServer : AmbushPassive.IsReady(_unit);
            if (ready == _dimmed) return;
            _dimmed = ready;
            _block ??= new MaterialPropertyBlock();
            foreach (Renderer r in _body)
            {
                if (r == null) continue;
                if (!ready || r.sharedMaterial == null)
                {
                    r.SetPropertyBlock(null);
                    continue;
                }
                int id = r.sharedMaterial.HasProperty(BaseColorId) ? BaseColorId : ColorId;
                if (!r.sharedMaterial.HasProperty(id)) continue;
                Color c = r.sharedMaterial.GetColor(id);
                float grey = c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f;
                Color dim = Color.Lerp(new Color(grey, grey, grey, c.a), c, Saturation) * Brightness;
                dim.a = c.a;
                _block.Clear();
                _block.SetColor(id, dim);
                r.SetPropertyBlock(_block);
            }
        }
    }
}
