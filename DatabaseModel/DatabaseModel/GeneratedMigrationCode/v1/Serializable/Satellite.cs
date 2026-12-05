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
	public class SatelliteSerializable : SerializableItem
	{
		public SatelliteSerializable()
		{
			ItemType = ItemType.Satellite;
			FileName = "Satellite.json";
		}

		[DefaultValue("")]
		public string Name;
		[DefaultValue("")]
		public string ModelImage;
		public float ModelScale;
		public SizeClass SizeClass;
		public bool NotAvailableInBlackMarket;
		[DefaultValue("")]
		public string Layout;
		public BarrelSerializable[] Barrels;
		[DefaultValue(0.75f)]
		public float Steadiness = 0.75f;
		[DefaultValue("")]
		public string HitPoints;
		public int RespawnTime;
		public ColliderShapeSerializable[] Collider;
	}
}
