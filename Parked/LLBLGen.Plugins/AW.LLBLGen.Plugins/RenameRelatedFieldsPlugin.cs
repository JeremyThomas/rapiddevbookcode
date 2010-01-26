using System;
using System.Linq;
using System.Windows.Forms;
using SD.LLBLGen.Pro.ApplicationCore;
using SD.LLBLGen.Pro.ApplicationCore.Entities;

namespace AW.LLBLGen.Plugins
{
	/// <summary>
	/// http://www.llblgen.com/tinyforum/Messages.aspx?ThreadID=15362
	/// </summary>
	public class RenameRelatedFieldsPlugin: PluginBase
	{
		private const string Build = "04032009";
		private const string CollectionSuffix = "Collection";
		public const string Description = "Plug-in to rename related fields based on the related entity name. Useful if you change the name of an entity and want the fields of related entities to change as well.";
		private const string EntitySuffix = "Entity";
		public const string PluginName = "Rename related fields based on the related entity name";
		private const string Vendor = "AW: Jeremy Thomas";
		private const string Version = "1.1.0.0";

		private static readonly string[] SuffixesAndPrefixesToLeave = new[]
		                                                              	{
		                                                              		"Header", "Headers", "Child", "Parent",
		                                                              		"PersonOrganisation", "EnteredBy", "UpdatedBy", EntitySuffix, CollectionSuffix
		                                                              	};

		#region Overrides of PluginBase

		public override void Execute()
		{
			ProgressTaskInit(Entities.Count);
			foreach (EntityDefinition entity in Entities)
			{
				ProgressTaskStart("Processing entity: " + entity.Name);
				var fields = entity.Fields.ToList();
				foreach (EntityRelation relation in entity.Relations)
				{
					var entityChanged = false;
					var oldPropertyName = relation.UtilizingPropertyName;
					var newPropertyName = GeneralUtils.CreateUtilizingPropertyName(relation, ProjectToTarget.Properties);
					//Make sure 'Setting up pluralization and singularization of names' is done as descibed here: http://www.llblgen.com/documentation/2.6/hh_start.htm
					//else newPropertyName will be singular
					if (fields.Where(f => f.FieldName == newPropertyName).Count() > 0)
						if (relation.RelationType == EntityRelationType.OneToMany || relation.RelationType == EntityRelationType.ManyToMany)
							newPropertyName += CollectionSuffix;
						else
							newPropertyName += EntitySuffix;

					if (ShouldUpdateRelationName(entity, relation, newPropertyName))
					{
						relation.UtilizingPropertyName = newPropertyName;
						base.LogLineToApplicationOutput(string.Format("Related field '{0}' of entity '{1}' has been changed to '{2}' ", oldPropertyName, entity.Name, newPropertyName), "RenameRelatedFieldsPlugin", false, true);
						entityChanged = true;
					}
					if (entityChanged)
					{
						entity.MarkEntityDefinitionAsChanged(ObjectChangeType.EntityFields);
						entity.MarkEntityDefinitionRequiresRedraw(ObjectChangeType.EntityFields);
					}
				}
				ProgressTaskComplete();
			}
		}

		private static bool ShouldUpdateRelationName(EntityDefinition entity, EntityRelation relation, string newPropertyName)
		{
			var ShouldUpdate = relation.UtilizingPropertyName != newPropertyName
			                   && entity.Relations.Cast<EntityRelation>().Where(r => r.UtilizingPropertyName == newPropertyName).Count() == 0;
			//	if (ShouldUpdate && relation.UtilizingPropertyName.Contains(newPropertyName.Replace(CollectionSuffix, "")))
			if (ShouldUpdate)
				foreach (var xfix in SuffixesAndPrefixesToLeave)
					if (relation.UtilizingPropertyName.EndsWith(xfix) || relation.UtilizingPropertyName.StartsWith(xfix))
						return false;
			return ShouldUpdate;
		}

		public override PluginDescription Describe()
		{
			var toReturn = base.Describe();

			toReturn.Description = Description;
			toReturn.Id = new Guid("{04316D75-2286-4afd-A193-6DF2B59048C1}");
			toReturn.Name = PluginName;
			toReturn.ShowProgressViewerDuringExecution = true;
			toReturn.TargetType = PluginTargetType.Entity | PluginTargetType.Project;
			toReturn.TypeOfPlugin = PluginType.SingleAndMultiElementPlugin;
			toReturn.Vendor = Vendor;
			toReturn.Build = Build;
			toReturn.Version = Version;
			return toReturn;
		}

		/// <summary>
		/// Gets the configuration control.
		/// </summary>
		/// <returns></returns>
		public override Control GetConfigurationControl()
		{
			return new RenameRelatedFieldsControl();
		}

		#endregion
	}
}