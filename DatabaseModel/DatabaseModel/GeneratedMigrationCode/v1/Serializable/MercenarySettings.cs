//-------------------------------------------------------------------------------
//                                                                               
//    This code was automatically generated.                                     
//    Changes to this file may cause incorrect behavior and will be lost if      
//    the code is regenerated.                                                   
//                                                                               
//-------------------------------------------------------------------------------

using System;
using System.ComponentModel;
using EditorDatabase.Model;
using DatabaseMigration.v1.Enums;

namespace DatabaseMigration.v1.Serializable
{
	[Serializable]
	public class MercenarySettingsSerializable : SerializableItem
	{
		public MercenarySettingsSerializable()
		{
			ItemType = ItemType.MercenarySettings;
			FileName = "MercenarySettings.json";
		}

		[DefaultValue(30)]
		public int AttackBonus = 30;
		[DefaultValue(30)]
		public int DefenseBonus = 30;
		[DefaultValue(20)]
		public int VeteranBonus = 20;
		[DefaultValue(70)]
		public int BerserkerBonus = 70;
		[DefaultValue(0.75f)]
		public float ExtraLifeRevivalChance = 0.75f;
		[DefaultValue(5f)]
		public float CheaterEffectDuration = 5f;
		[DefaultValue(0.5f)]
		public float CheaterActivationChance = 0.5f;
		[DefaultValue(100f)]
		public float DashEffectStrength = 100f;
		public int GodModeVisualEffect;
	}
}
