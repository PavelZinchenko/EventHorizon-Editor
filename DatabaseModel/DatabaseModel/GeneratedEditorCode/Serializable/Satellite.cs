//-------------------------------------------------------------------------------
//                                                                               
//    This code was automatically generated.                                     
//    Changes to this file may cause incorrect behavior and will be lost if      
//    the code is regenerated.                                                   
//                                                                               
//-------------------------------------------------------------------------------

using System;
using System.ComponentModel;
using EditorDatabase.Enums;
using EditorDatabase.Model;

namespace EditorDatabase.Serializable
{
	[Serializable]
	public class SatelliteSerializable : SerializableItem
	{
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
