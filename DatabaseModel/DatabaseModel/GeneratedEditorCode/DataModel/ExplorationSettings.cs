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
	public partial class ExplorationSettings
	{
		partial void OnDataDeserialized(ExplorationSettingsSerializable serializable, Database database);
		partial void OnDataSerialized(ref ExplorationSettingsSerializable serializable);

		public static ExplorationSettings Create(ExplorationSettingsSerializable serializable, Database database)
		{
			if (serializable == null) return DefaultValue;
			return new ExplorationSettings(serializable, database);
		}

		private ExplorationSettings(ExplorationSettingsSerializable serializable, Database database)
		{
			OutpostShip = database.GetShipId(serializable.OutpostShip);
			TurretShip = database.GetShipId(serializable.TurretShip);
			InfectedPlanetFaction = database.GetFactionId(serializable.InfectedPlanetFaction);
			HiveShipBuild = database.GetShipBuildId(serializable.HiveShipBuild);
			GasCloudDPS = serializable.GasCloudDPS;
			WorldSize = new NumericValue<int>(serializable.WorldSize, 50, 2048);
			NumberOfAsteroids = new NumericValue<int>(serializable.NumberOfAsteroids, 0, 100);
			OnDataDeserialized(serializable, database);
		}

		public void Save(ExplorationSettingsSerializable serializable)
		{
			serializable.OutpostShip = OutpostShip.Value;
			serializable.TurretShip = TurretShip.Value;
			serializable.InfectedPlanetFaction = InfectedPlanetFaction.Value;
			serializable.HiveShipBuild = HiveShipBuild.Value;
			serializable.GasCloudDPS = GasCloudDPS;
			serializable.WorldSize = WorldSize.Value;
			serializable.NumberOfAsteroids = NumberOfAsteroids.Value;
			OnDataSerialized(ref serializable);
		}

		public ItemId<Ship> OutpostShip = ItemId<Ship>.Empty;
		public ItemId<Ship> TurretShip = ItemId<Ship>.Empty;
		public ItemId<Faction> InfectedPlanetFaction = ItemId<Faction>.Empty;
		public ItemId<ShipBuild> HiveShipBuild = ItemId<ShipBuild>.Empty;
		public string GasCloudDPS;
		public NumericValue<int> WorldSize = new NumericValue<int>(0, 50, 2048);
		public NumericValue<int> NumberOfAsteroids = new NumericValue<int>(0, 0, 100);

		public static ExplorationSettings DefaultValue { get; private set; }
	}
}
