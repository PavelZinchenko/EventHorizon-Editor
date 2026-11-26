//-------------------------------------------------------------------------------
//                                                                               
//    This code was automatically generated.                                     
//    Changes to this file may cause incorrect behavior and will be lost if      
//    the code is regenerated.                                                   
//                                                                               
//-------------------------------------------------------------------------------

using System.Linq;
using EditorDatabase.Enums;
using EditorDatabase.Serializable;
using EditorDatabase.Model;

namespace EditorDatabase.DataModel
{
	public partial class MercenarySettings
	{
		partial void OnDataDeserialized(MercenarySettingsSerializable serializable, Database database);
		partial void OnDataSerialized(ref MercenarySettingsSerializable serializable);

		public static MercenarySettings Create(MercenarySettingsSerializable serializable, Database database)
		{
			if (serializable == null) return DefaultValue;
			return new MercenarySettings(serializable, database);
		}

		private MercenarySettings(MercenarySettingsSerializable serializable, Database database)
		{
			AttackBonus = new NumericValue<int>(serializable.AttackBonus, -2147483648, 2147483647);
			DefenseBonus = new NumericValue<int>(serializable.DefenseBonus, -2147483648, 2147483647);
			VeteranBonus = new NumericValue<int>(serializable.VeteranBonus, -2147483648, 2147483647);
			BerserkerBonus = new NumericValue<int>(serializable.BerserkerBonus, -2147483648, 2147483647);
			ExtraLifeRevivalChance = new NumericValue<float>(serializable.ExtraLifeRevivalChance, 0f, 1f);
			CheaterEffectDuration = new NumericValue<float>(serializable.CheaterEffectDuration, 1f, 3.402823E+38f);
			CheaterActivationChance = new NumericValue<float>(serializable.CheaterActivationChance, 0f, 1f);
			DashEffectStrength = new NumericValue<float>(serializable.DashEffectStrength, 0f, 3.402823E+38f);
			GodModeVisualEffect = database.GetVisualEffectId(serializable.GodModeVisualEffect);
			OnDataDeserialized(serializable, database);
		}

		public void Save(MercenarySettingsSerializable serializable)
		{
			serializable.AttackBonus = AttackBonus.Value;
			serializable.DefenseBonus = DefenseBonus.Value;
			serializable.VeteranBonus = VeteranBonus.Value;
			serializable.BerserkerBonus = BerserkerBonus.Value;
			serializable.ExtraLifeRevivalChance = ExtraLifeRevivalChance.Value;
			serializable.CheaterEffectDuration = CheaterEffectDuration.Value;
			serializable.CheaterActivationChance = CheaterActivationChance.Value;
			serializable.DashEffectStrength = DashEffectStrength.Value;
			serializable.GodModeVisualEffect = GodModeVisualEffect.Value;
			OnDataSerialized(ref serializable);
		}

		public NumericValue<int> AttackBonus = new NumericValue<int>(0, -2147483648, 2147483647);
		public NumericValue<int> DefenseBonus = new NumericValue<int>(0, -2147483648, 2147483647);
		public NumericValue<int> VeteranBonus = new NumericValue<int>(0, -2147483648, 2147483647);
		public NumericValue<int> BerserkerBonus = new NumericValue<int>(0, -2147483648, 2147483647);
		public NumericValue<float> ExtraLifeRevivalChance = new NumericValue<float>(0, 0f, 1f);
		public NumericValue<float> CheaterEffectDuration = new NumericValue<float>(0, 1f, 3.402823E+38f);
		public NumericValue<float> CheaterActivationChance = new NumericValue<float>(0, 0f, 1f);
		public NumericValue<float> DashEffectStrength = new NumericValue<float>(0, 0f, 3.402823E+38f);
		public ItemId<VisualEffect> GodModeVisualEffect = ItemId<VisualEffect>.Empty;

		public static MercenarySettings DefaultValue { get; private set; }
	}
}
