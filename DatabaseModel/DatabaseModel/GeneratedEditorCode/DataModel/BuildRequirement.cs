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

	public interface IBuildRequirementContent
	{
		void Load(BuildRequirementSerializable serializable, Database database);
		void Save(ref BuildRequirementSerializable serializable);
	}

	public partial class BuildRequirement : IDataAdapter
	{
		partial void OnDataDeserialized(BuildRequirementSerializable serializable, Database database);
		partial void OnDataSerialized(ref BuildRequirementSerializable serializable);

		private static IBuildRequirementContent CreateContent(BuildRequirementType type)
		{
			switch (type)
			{
				case BuildRequirementType.Empty:
					return new BuildRequirementEmptyContent();
				case BuildRequirementType.Any:
					return new BuildRequirement_Any();
				case BuildRequirementType.All:
					return new BuildRequirement_All();
				case BuildRequirementType.None:
					return new BuildRequirement_None();
				case BuildRequirementType.Faction:
					return new BuildRequirement_Faction();
				case BuildRequirementType.ShipType:
					return new BuildRequirement_ShipType();
				case BuildRequirementType.ShipRarity:
					return new BuildRequirement_ShipRarity();
				case BuildRequirementType.SuitableForLevel:
					return new BuildRequirementEmptyContent();
				default:
					throw new DatabaseException("BuildRequirement: Invalid content type - " + type);
			}
		}

		public static BuildRequirement Create(BuildRequirementSerializable serializable, Database database)
		{
			if (serializable == null) return DefaultValue;
			return new BuildRequirement(serializable, database);
		}

		public BuildRequirement()
		{
			_content = new BuildRequirementEmptyContent();
		}

		private BuildRequirement(BuildRequirementSerializable serializable, Database database)
		{
			Type = serializable.Type;
			_content = CreateContent(serializable.Type);
			_content.Load(serializable, database);

			OnDataDeserialized(serializable, database);
		}

		public BuildRequirementSerializable Serialize()
		{
			var serializable = new BuildRequirementSerializable();
			serializable.Requirements = null;
			serializable.Factions = null;
			serializable.ShipType = 0;
			serializable.Rarity = 0;
			_content.Save(ref serializable);
			serializable.Type = Type;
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

		private IBuildRequirementContent _content;
		public BuildRequirementType Type;

		public static BuildRequirement DefaultValue { get; private set; }
	}

	public class BuildRequirementEmptyContent : IBuildRequirementContent
	{
		public void Load(BuildRequirementSerializable serializable, Database database) {}
		public void Save(ref BuildRequirementSerializable serializable) {}
	}

	public partial class BuildRequirement_Any : IBuildRequirementContent
	{
		partial void OnDataDeserialized(BuildRequirementSerializable serializable, Database database);
		partial void OnDataSerialized(ref BuildRequirementSerializable serializable);

		public void Load(BuildRequirementSerializable serializable, Database database)
		{
			Requirements = serializable.Requirements?.Select(item => BuildRequirement.Create(item, database)).ToArray();

			OnDataDeserialized(serializable, database);
		}

		public void Save(ref BuildRequirementSerializable serializable)
		{
			if (Requirements == null || Requirements.Length == 0)
			    serializable.Requirements = null;
			else
			    serializable.Requirements = Requirements.Select(item => item.Serialize()).ToArray();
			OnDataSerialized(ref serializable);
		}

		public BuildRequirement[] Requirements;
	}

	public partial class BuildRequirement_All : IBuildRequirementContent
	{
		partial void OnDataDeserialized(BuildRequirementSerializable serializable, Database database);
		partial void OnDataSerialized(ref BuildRequirementSerializable serializable);

		public void Load(BuildRequirementSerializable serializable, Database database)
		{
			Requirements = serializable.Requirements?.Select(item => BuildRequirement.Create(item, database)).ToArray();

			OnDataDeserialized(serializable, database);
		}

		public void Save(ref BuildRequirementSerializable serializable)
		{
			if (Requirements == null || Requirements.Length == 0)
			    serializable.Requirements = null;
			else
			    serializable.Requirements = Requirements.Select(item => item.Serialize()).ToArray();
			OnDataSerialized(ref serializable);
		}

		public BuildRequirement[] Requirements;
	}

	public partial class BuildRequirement_None : IBuildRequirementContent
	{
		partial void OnDataDeserialized(BuildRequirementSerializable serializable, Database database);
		partial void OnDataSerialized(ref BuildRequirementSerializable serializable);

		public void Load(BuildRequirementSerializable serializable, Database database)
		{
			Requirements = serializable.Requirements?.Select(item => BuildRequirement.Create(item, database)).ToArray();

			OnDataDeserialized(serializable, database);
		}

		public void Save(ref BuildRequirementSerializable serializable)
		{
			if (Requirements == null || Requirements.Length == 0)
			    serializable.Requirements = null;
			else
			    serializable.Requirements = Requirements.Select(item => item.Serialize()).ToArray();
			OnDataSerialized(ref serializable);
		}

		public BuildRequirement[] Requirements;
	}

	public partial class BuildRequirement_Faction : IBuildRequirementContent
	{
		partial void OnDataDeserialized(BuildRequirementSerializable serializable, Database database);
		partial void OnDataSerialized(ref BuildRequirementSerializable serializable);

		public void Load(BuildRequirementSerializable serializable, Database database)
		{
			Factions.Value = DataModel.RequiredFactions.Create(serializable.Factions, database);

			OnDataDeserialized(serializable, database);
		}

		public void Save(ref BuildRequirementSerializable serializable)
		{
			serializable.Factions = Factions.Value?.Serialize();
			OnDataSerialized(ref serializable);
		}

		public ObjectWrapper<RequiredFactions> Factions = new(DataModel.RequiredFactions.DefaultValue);
	}

	public partial class BuildRequirement_ShipType : IBuildRequirementContent
	{
		partial void OnDataDeserialized(BuildRequirementSerializable serializable, Database database);
		partial void OnDataSerialized(ref BuildRequirementSerializable serializable);

		public void Load(BuildRequirementSerializable serializable, Database database)
		{
			ShipType = serializable.ShipType;

			OnDataDeserialized(serializable, database);
		}

		public void Save(ref BuildRequirementSerializable serializable)
		{
			serializable.ShipType = ShipType;
			OnDataSerialized(ref serializable);
		}

		public ShipType ShipType;
	}

	public partial class BuildRequirement_ShipRarity : IBuildRequirementContent
	{
		partial void OnDataDeserialized(BuildRequirementSerializable serializable, Database database);
		partial void OnDataSerialized(ref BuildRequirementSerializable serializable);

		public void Load(BuildRequirementSerializable serializable, Database database)
		{
			Rarity = serializable.Rarity;

			OnDataDeserialized(serializable, database);
		}

		public void Save(ref BuildRequirementSerializable serializable)
		{
			serializable.Rarity = Rarity;
			OnDataSerialized(ref serializable);
		}

		public ShipRarity Rarity;
	}

}

