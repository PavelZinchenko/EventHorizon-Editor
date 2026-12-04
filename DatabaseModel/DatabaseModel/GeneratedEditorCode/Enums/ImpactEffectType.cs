//-------------------------------------------------------------------------------
//                                                                               
//    This code was automatically generated.                                     
//    Changes to this file may cause incorrect behavior and will be lost if      
//    the code is regenerated.                                                   
//                                                                               
//-------------------------------------------------------------------------------

namespace EditorDatabase.Enums
{
	public enum ImpactEffectType
	{
		Damage,
		Push,
		Pull,
		DrainEnergy,
		SiphonHitPoints,
		SlowDown,
		CaptureDrones,
		Repair,
		RestoreLifetime,
		Devour,
		Teleport,
		DrainShield,
		DriveDronesCrazy,
		IgnoreShield,
		RechargeShield,
		RechargeEnergy,
		ProgressiveDamage,
		PushFromCenter,
		PullToCenter,
		Roll,
		DamageWithFalloff,
		PushFromCenterWithFalloff,
		[TooltipText("Momentum hit: momentum = bullet velocity * Power, scaled by charge and the bullet mass modification.\nPushes the target with the momentum at the contact point and deals |momentum| * Factor damage of DamageType. Factor 0: push only")]
		Impulse,
	}
}
