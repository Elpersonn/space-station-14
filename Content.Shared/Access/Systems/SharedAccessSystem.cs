using Content.Shared.Access.Components;
using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Shared.Access.Systems
{

    [Flags]
    public enum AccessType : long
    {
        Maintenance = 1L,
        External = 1L << 1,
        Command = 1L << 2,
        Captain = 1L << 3,
        HeadOfPersonnel = 1L << 4,
        EmergencyShuttleRepealAll = 1L << 5,
        Cryogenics = 1L << 6,
        Quartermaster = 1L << 7,
        Cargo = 1L << 8,
        Salvage = 1L << 9,
        ChiefEngineer = 1L << 10,
        Engineering = 1L << 11,
        Atmospherics = 1L << 12,
        ChiefMedicalOfficer = 1L << 13,
        Medical = 1L << 14,
        Chemistry = 1L << 15,
        Paramedic = 1L << 16,
        ResearchDirector = 1L << 17,
        Research = 1L << 18,
        Xenoborg = 1L << 19,
        Wizard = 1L << 20,
        NuclearOperative = 1L << 21,
        SyndicateAgent = 1L << 22,
        Borg = 1L << 23,
        BasicSilicon = 1L << 24,
        StationAi = 1L << 25,
        Bar = 1L << 26,
        Kitchen = 1L << 27,
        Hydroponics = 1L << 28,
        Service = 1L << 29,
        Janitor = 1L << 30,
        Theatre = 1L << 31,
        Chapel = 1L << 32,
        Lawyer = 1L << 33,
        HeadOfSecurity = 1L << 34,
        Security = 1L << 35,
        Armory = 1L << 36,
        Brig = 1L << 37,
        Detective = 1L << 38,
        GenpopEnter = 1L << 39,
        GenpopLeave = 1L << 40,
        CentralCommand = 1L << 41,
    }
    
    [Flags]
    public enum AccessGroups : long
    {
        Cargo = AccessType.Quartermaster | AccessType.Cargo | AccessType.Salvage,
        Medical = AccessType.ChiefMedicalOfficer | AccessType.Medical | AccessType.Chemistry | AccessType.Paramedic,
        Security = AccessType.HeadOfSecurity | AccessType.Security | AccessType.Armory | AccessType.Brig | AccessType.Detective | AccessType.Cryogenics,
        Engineering = AccessType.ChiefEngineer | AccessType.Engineering | AccessType.Atmospherics,
        Research = AccessType.ResearchDirector | AccessType.Research,
        Command = AccessType.Captain | AccessType.HeadOfPersonnel | AccessType.Command | AccessType.Cryogenics 
        | AccessType.ChiefEngineer | AccessType.ChiefMedicalOfficer | AccessType.ResearchDirector | AccessType.Quartermaster,
        Service = AccessType.Bar | AccessType.Kitchen | AccessType.Hydroponics | AccessType.Service | AccessType.Janitor 
        | AccessType.Theatre | AccessType.Chapel | AccessType.Lawyer,
        Silicon = AccessType.Borg | AccessType.BasicSilicon | AccessType.StationAi,

    }
    public abstract partial class SharedAccessSystem : EntitySystem
    {
        public override void Initialize()
        {
            base.Initialize();

            SubscribeLocalEvent<AccessComponent, MapInitEvent>(OnAccessInit);
            SubscribeLocalEvent<AccessComponent, GetAccessTagsEvent>(OnGetAccessTags);
        }

        private void OnAccessInit(EntityUid uid, AccessComponent component, MapInitEvent args)
        {
            // Add all tags in groups to the list of tags.
            foreach (var group in component.Groups)
            {
                if (!ProtoMan.Resolve<AccessGroupPrototype>(group, out var proto))
                    continue;

                component.Tags.UnionWith(proto.Tags);
                Dirty(uid, component);
            }
        }

        private void OnGetAccessTags(EntityUid uid, AccessComponent component, ref GetAccessTagsEvent args)
        {
            if (!component.Enabled)
                return;

            args.Tags.UnionWith(component.Tags);
        }

        public void SetAccessEnabled(EntityUid uid, bool val, AccessComponent? component = null)
        {
            if (!Resolve(uid, ref component, false))
                return;
            component.Enabled = val;
            Dirty(uid, component);
        }

        /// <summary>
        ///     Replaces the set of access tags we have with the provided set.
        /// </summary>
        /// <param name="access">The new access tags</param>
        public bool TrySetTags(EntityUid uid, IEnumerable<ProtoId<AccessLevelPrototype>> newTags, AccessComponent? access = null)
        {
            if (!Resolve(uid, ref access))
                return false;

            access.Tags.Clear();
            access.Tags.UnionWith(newTags);
            Dirty(uid, access);

            return true;
        }

        /// <summary>
        ///     Gets the set of access tags.
        /// </summary>
        /// <param name="access">The new access tags</param>
        public IEnumerable<ProtoId<AccessLevelPrototype>>? TryGetTags(EntityUid uid, AccessComponent? access = null)
        {
            return !Resolve(uid, ref access) ? null : access.Tags;
        }

        public bool TryAddGroups(EntityUid uid, IEnumerable<ProtoId<AccessGroupPrototype>> newGroups, AccessComponent? access = null)
        {
            if (!Resolve(uid, ref access))
                return false;

            foreach (var group in newGroups)
            {
                if (!ProtoMan.Resolve<AccessGroupPrototype>(group, out var proto))
                    continue;

                access.Tags.UnionWith(proto.Tags);
            }

            Dirty(uid, access);
            return true;
        }

        /// <summary>
        /// Set the access on an <see cref="AccessComponent"/> to the access for a specific job.
        /// </summary>
        /// <param name="uid">The ID of the entity with the access component.</param>
        /// <param name="prototype">The job prototype to use access from.</param>
        /// <param name="extended">Whether to apply extended job access.</param>
        /// <param name="access">The access component.</param>
        public void SetAccessToJob(
            EntityUid uid,
            JobPrototype prototype,
            bool extended,
            AccessComponent? access = null)
        {
            if (!Resolve(uid, ref access))
                return;

            access.Tags.Clear();
            access.Tags.UnionWith(prototype.Access);
            Dirty(uid, access);

            TryAddGroups(uid, prototype.AccessGroups, access);

            if (extended)
            {
                access.Tags.UnionWith(prototype.ExtendedAccess);
                TryAddGroups(uid, prototype.ExtendedAccessGroups, access);
            }
        }
    }
}
