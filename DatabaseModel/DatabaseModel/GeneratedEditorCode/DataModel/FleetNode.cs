//-------------------------------------------------------------------------------
//                                                                               
//    This code was automatically generated.                                     
//    Changes to this file may cause incorrect behavior and will be lost if      
//    the code is regenerated.                                                   
//                                                                               
//-------------------------------------------------------------------------------

using System.Linq;
using System.Collections.Generic;
using EditorDatabase.Enums;
using EditorDatabase.Serializable;
using EditorDatabase.Model;

namespace EditorDatabase.DataModel
{

	public interface IFleetNodeContent
	{
		void Load(FleetNodeSerializable serializable, Database database);
		void Save(ref FleetNodeSerializable serializable);
	}

	public partial class FleetNode : IDataAdapter
	{
		partial void OnDataDeserialized(FleetNodeSerializable serializable, Database database);
		partial void OnDataSerialized(ref FleetNodeSerializable serializable);

		private static IFleetNodeContent CreateContent(FleetNodeType type)
		{
			switch (type)
			{
				case FleetNodeType.Empty:
					return new FleetNodeEmptyContent();
				case FleetNodeType.Group:
					return new FleetNode_Group();
				case FleetNodeType.RandomShips:
					return new FleetNode_RandomShips();
				case FleetNodeType.SpecificShips:
					return new FleetNode_SpecificShips();
				case FleetNodeType.Fleet:
					return new FleetNode_Fleet();
				default:
					throw new DatabaseException("FleetNode: Invalid content type - " + type);
			}
		}

		public static FleetNode Create(FleetNodeSerializable serializable, Database database)
		{
			if (serializable == null) return DefaultValue;
			return new FleetNode(serializable, database);
		}

		public FleetNode()
		{
			_content = new FleetNodeEmptyContent();
		}

		private FleetNode(FleetNodeSerializable serializable, Database database)
		{
			Type = serializable.Type;
			LevelBonus = new NumericValue<int>(serializable.LevelBonus, -10000, 10000);
			_content = CreateContent(serializable.Type);
			_content.Load(serializable, database);

			OnDataDeserialized(serializable, database);
		}

		public FleetNodeSerializable Serialize()
		{
			var serializable = new FleetNodeSerializable();
			serializable.Shuffle = false;
			serializable.Nodes = null;
			serializable.Builds = null;
			serializable.Amount = "1 + MIN(3 + RANDOM_INT(0, 100) * RANDOM_INT(0, 100) / 2000, level / 3)";
			serializable.Unique = false;
			serializable.Requirement = null;
			serializable.Fleet = 0;
			_content.Save(ref serializable);
			serializable.Type = Type;
			serializable.LevelBonus = LevelBonus.Value;
			OnDataSerialized(ref serializable);
			return serializable;
		}

		public event System.Action LayoutChangedEvent;
		public event System.Action DataChangedEvent;

		public IEnumerable<IProperty> Properties
		{
			get
			{
				var type = GetType();

				yield return new Property(this, type.GetField("Type"), OnTypeChanged);
				yield return new Property(this, type.GetField("LevelBonus"), DataChangedEvent);

				foreach (var item in _content.GetType().GetFields().Where(f => f.IsPublic && !f.IsStatic))
					yield return new Property(_content, item, DataChangedEvent);
			}
		}

		private void OnTypeChanged()
		{
			_content = CreateContent(Type);
			DataChangedEvent?.Invoke();
			LayoutChangedEvent?.Invoke();
		}

		private IFleetNodeContent _content;
		public FleetNodeType Type;
		[TooltipText("Added to the level of the ships in this node and its child nodes")]
		public NumericValue<int> LevelBonus = new NumericValue<int>(0, -10000, 10000);

		public static FleetNode DefaultValue { get; private set; }
	}

	public class FleetNodeEmptyContent : IFleetNodeContent
	{
		public void Load(FleetNodeSerializable serializable, Database database) {}
		public void Save(ref FleetNodeSerializable serializable) {}
	}

	public partial class FleetNode_Group : IFleetNodeContent
	{
		partial void OnDataDeserialized(FleetNodeSerializable serializable, Database database);
		partial void OnDataSerialized(ref FleetNodeSerializable serializable);

		public void Load(FleetNodeSerializable serializable, Database database)
		{
			Shuffle = serializable.Shuffle;
			Nodes = serializable.Nodes?.Select(item => FleetNode.Create(item, database)).ToArray();

			OnDataDeserialized(serializable, database);
		}

		public void Save(ref FleetNodeSerializable serializable)
		{
			serializable.Shuffle = Shuffle;
			if (Nodes == null || Nodes.Length == 0)
			    serializable.Nodes = null;
			else
			    serializable.Nodes = Nodes.Select(item => item.Serialize()).ToArray();
			OnDataSerialized(ref serializable);
		}

		public bool Shuffle;
		public FleetNode[] Nodes;
	}

	public partial class FleetNode_RandomShips : IFleetNodeContent
	{
		partial void OnDataDeserialized(FleetNodeSerializable serializable, Database database);
		partial void OnDataSerialized(ref FleetNodeSerializable serializable);

		public void Load(FleetNodeSerializable serializable, Database database)
		{
			Amount = serializable.Amount;
			Unique = serializable.Unique;
			Requirement.Value = DataModel.BuildRequirement.Create(serializable.Requirement, database);

			OnDataDeserialized(serializable, database);
		}

		public void Save(ref FleetNodeSerializable serializable)
		{
			serializable.Amount = Amount;
			serializable.Unique = Unique;
			serializable.Requirement = Requirement.Value?.Serialize();
			OnDataSerialized(ref serializable);
		}

		public string Amount;
		[TooltipText("Each build appears only once")]
		public bool Unique;
		public ObjectWrapper<BuildRequirement> Requirement = new(DataModel.BuildRequirement.DefaultValue);
	}

	public partial class FleetNode_SpecificShips : IFleetNodeContent
	{
		partial void OnDataDeserialized(FleetNodeSerializable serializable, Database database);
		partial void OnDataSerialized(ref FleetNodeSerializable serializable);

		public void Load(FleetNodeSerializable serializable, Database database)
		{
			Shuffle = serializable.Shuffle;
			Builds = serializable.Builds?.Select(id => new Wrapper<ShipBuild> { Item = database.GetShipBuildId(id) }).ToArray();

			OnDataDeserialized(serializable, database);
		}

		public void Save(ref FleetNodeSerializable serializable)
		{
			serializable.Shuffle = Shuffle;
			if (Builds == null || Builds.Length == 0)
			    serializable.Builds = null;
			else
			    serializable.Builds = Builds.Select(wrapper => wrapper.Item.Value).ToArray();
			OnDataSerialized(ref serializable);
		}

		public bool Shuffle;
		public Wrapper<ShipBuild>[] Builds;
	}

	public partial class FleetNode_Fleet : IFleetNodeContent
	{
		partial void OnDataDeserialized(FleetNodeSerializable serializable, Database database);
		partial void OnDataSerialized(ref FleetNodeSerializable serializable);

		public void Load(FleetNodeSerializable serializable, Database database)
		{
			Fleet = database.GetFleetId(serializable.Fleet);
			if (Fleet.IsNull)
			    throw new DatabaseException(this.GetType().Name + ": Fleet cannot be null");

			OnDataDeserialized(serializable, database);
		}

		public void Save(ref FleetNodeSerializable serializable)
		{
			serializable.Fleet = Fleet.Value;
			OnDataSerialized(ref serializable);
		}

		[TooltipText("Only the Root of this fleet is used")]
		public ItemId<Fleet> Fleet = ItemId<Fleet>.Empty;
	}

}

