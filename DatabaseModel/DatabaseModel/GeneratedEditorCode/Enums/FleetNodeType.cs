//-------------------------------------------------------------------------------
//                                                                               
//    This code was automatically generated.                                     
//    Changes to this file may cause incorrect behavior and will be lost if      
//    the code is regenerated.                                                   
//                                                                               
//-------------------------------------------------------------------------------

namespace EditorDatabase.Enums
{
	public enum FleetNodeType
	{
		Empty = 0,
		[TooltipText("Adds the ships of all child nodes")]
		Group = 1,
		[TooltipText("Adds random enemy ships that meet the requirement")]
		RandomShips = 2,
		[TooltipText("Adds the listed builds")]
		SpecificShips = 3,
		[TooltipText("Adds the ships of another fleet")]
		Fleet = 4,
	}
}
