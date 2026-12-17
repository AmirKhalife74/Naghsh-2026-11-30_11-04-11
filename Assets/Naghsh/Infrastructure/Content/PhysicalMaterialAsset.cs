using Naghsh.Engine;
using UnityEngine;
namespace Naghsh.Content
{
    [CreateAssetMenu(menuName="Naghsh/Physical Material Preset",fileName="PhysicalMaterial")]
    public sealed class PhysicalMaterialAsset:ScriptableObject
    {
        [SerializeField]private AuthoredLiquidResponse liquidResponse=new AuthoredLiquidResponse();
        [SerializeField]private AuthoredMagnetism magnetism=new AuthoredMagnetism();
        [SerializeField]private string materialId;
        [SerializeField,Range(0,1)]private float friction=.5f;
        [SerializeField,Range(0,1)]private float restitution;
        [SerializeField]private bool hasDefaultMass;
        [SerializeField]private float defaultMass=1;
        public PhysicalMaterialDefinition Snapshot()=>new PhysicalMaterialDefinition(materialId,friction,restitution,hasDefaultMass?defaultMass:(float?)null,magnetism?.Snapshot(),liquidResponse?.Snapshot());
    }
}
