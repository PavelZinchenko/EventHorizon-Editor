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
	public class FleetNodeSerializable
	{
		public FleetNodeType Type;
		public int LevelBonus;
		public bool Shuffle;
		public FleetNodeSerializable[] Nodes;
		public int[] Builds;
		[DefaultValue("1 + MIN(3 + RANDOM_INT(0, 100) * RANDOM_INT(0, 100) / 2000, level / 3)")]
		public string Amount = "1 + MIN(3 + RANDOM_INT(0, 100) * RANDOM_INT(0, 100) / 2000, level / 3)";
		public bool Unique;
		public BuildRequirementSerializable Requirement;
		public int Fleet;
	}
}
