using Microsoft.AspNetCore.Components.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Collections.Generic;
using System.Net.Sockets;
using TeknolojeSP.DTO.UserDTO;
using TeknolojeSP.DTOs.GroupDTO;
using TeknolojeSP.Enums;
using TeknolojeSP.Models;
using TeknolojeSP.Repositories;
using TeknolojeSP.Services;

namespace TeknolojeSP.Services
{
    public interface IGroupService
    {
        Task<List<ReadGroupDTO>> GetAllAsync();
        Task<bool> CreateAsync(CreateOrUpdateGroupDTO dto);
        Task UpdateAsync(int id, CreateOrUpdateGroupDTO dto);
        Task<(bool IsSuccess, string Message)> DeleteAsync(int id);

    }
    public class GroupService : IGroupService
    {

        private readonly IGroupRepository _groupRepository;
        private readonly IUserRepository _userRepository;
        private readonly AppDbContext _context;

        public GroupService(IGroupRepository groupRepository, IUserRepository userRepository, AppDbContext context)
        {
            _groupRepository = groupRepository;
            _userRepository = userRepository;
            _context = context;
        }

        public async Task<List<ReadGroupDTO>> GetAllAsync()
        {
            var groups = await _groupRepository.GetAllAsync();
            var users = await _userRepository.GetAllAsync();

            return groups.Select(g => new ReadGroupDTO
            {
                Id = g.Id,
                Name = g.Name,
                //ClientId = g.ClientId,
                //ClientName = g.ClientId != 0
                //    ? users.FirstOrDefault(u => u.Id == g.ClientId)?.FirstName + " " + users.FirstOrDefault(u => u.Id == g.ClientId)?.LastName
                //    : "N/A",
                Clients = g.Clients.Where(x => x.User.DeletedAt == null).Select(c => new ReadClientDto
                {
                    id = c.User.Id,
                    name = $"{c.User.FirstName} {c.User.LastName}"
                }).ToList(),

                ProjectId = g.ProjectId,
                ProjectName = g.Project.Name,
                ResourceOwners = g.ResourceOwners.Where(g => g.User.DeletedAt == null).Select(r => new ResourceDTO
                {
                        id = r.User.Id,
                        name = $"{r.User.FirstName} {r.User.LastName}"
                }).ToList(),

                Resources = g.Resources.Where(g => g.User.DeletedAt == null).Select(r => new ResourceDTO
                {
                    id = r.User.Id,
                    name = r.User.FirstName + " " + r.User.LastName
                }).ToList()
            }).ToList();
        }

        public async Task<bool> CreateAsync(CreateOrUpdateGroupDTO dto)
        {
            //Search for existing group names
            var existing = await _groupRepository.GetAllAsync();
            if (existing.Any(g => g.Name.ToLower() == dto.Name.ToLower()))
                throw new InvalidOperationException("Group name already exists.");

            //One group can only have one project
            if (existing.Any(g => g.ProjectId == dto.ProjectId))
                throw new InvalidOperationException("A group for this project already exists.");

            var resourceUserIds = dto.Resources.Select(r => r.id).ToList();
            var validResourceIds = await _userRepository.FilterDeletedUserIds(resourceUserIds);
            var resourceUsers = await _userRepository.GetByIdsAsync(validResourceIds);
            var ownerUserIds = dto.ResourceOwners?.Select(r => r.id).ToList() ?? new List<int>();

            if(dto.Clients == null || dto.Clients.Count <= 0)
                throw new InvalidOperationException("One or More Clients are Required For Creating Group");

            List<int> ClientIds = dto.Clients.Select(x => x.id).ToList();   

            var client = await _userRepository.GetClientUserByIdAsync(ClientIds);

            if (client.IsNullOrEmpty() || client.Count <= 0)
                throw new InvalidOperationException("Client user is invalid or deleted.");

            //Check if resources are not deleted
            if (validResourceIds.Count != resourceUserIds.Count)
                throw new InvalidOperationException("One or more resource users are deleted.");

            //Check if resource owners are not deleted
            var validOwnerIds = await _userRepository.FilterDeletedUserIds(ownerUserIds);
            if (validOwnerIds.Count != ownerUserIds.Count)
                throw new InvalidOperationException("One or more resource owners are deleted.");

            //Check if resources contain atleast one dev && one client||QA or else no one
            if (validResourceIds.Any())
            {
                bool hasDeveloper = resourceUsers.Any(u => u.Role.Name.Equals("DEVELOPER", StringComparison.OrdinalIgnoreCase));
                bool hasQA = resourceUsers.Any(u => u.Role.Name.Equals("QA", StringComparison.OrdinalIgnoreCase));
                bool hasClient = resourceUsers.Any(u => u.Role.Name.Equals("Client", StringComparison.OrdinalIgnoreCase));

                if (!hasDeveloper || !(hasQA || hasClient))
                    throw new InvalidOperationException("Group must include at least one Developer and either a QA or a Client who acts as a QA or no users at all.");
            }
            //Check if resource owner is from resources
            if (!ownerUserIds.All(id => resourceUserIds.Contains(id)))
                throw new InvalidOperationException("All resource owners must also be included in the resources list.");

            var group = new Group
            {
                Name = dto.Name,
                ProjectId = dto.ProjectId
            };

            return await _groupRepository.CreateAsync(group, validResourceIds, validOwnerIds, ClientIds);
        }

        public async Task UpdateAsync(int id, CreateOrUpdateGroupDTO dto)
        {
            //Get existing group info
            var existinggroup = await _groupRepository.GetByIdAsync(id);
            if (existinggroup == null)
                throw new InvalidOperationException("Group not found.");

            //Check for open tickets for this group's project
            var relatedTickets = await _context.Tickets
                .Where(t => t.ProjectId == existinggroup.ProjectId)
                .Select(t => new { t.Id, t.Status })
                .ToListAsync();

            List<int> ClientsIds = dto.Clients.Select(x => x.id).ToList();

            //Check if client is not deleted
            var valiedclient = await _userRepository.GetClientUserByIdAsync(ClientsIds);
            if (valiedclient == null || valiedclient.Count <= 0)
                throw new InvalidOperationException("Client user is invalid or deleted.");

            //Check if resource owner is from resources
            //Condition: Check if both are empty or not
            var resourceUserIds = dto.Resources.Select(r => r.id).ToList();
            var ownerUserIds = dto.ResourceOwners?.Select(r => r.id).ToList() ?? new List<int>();
            if (!ownerUserIds.All(id => resourceUserIds.Contains(id)) && (dto.ResourceOwners.Any() && dto.Resources.Any()))
                throw new InvalidOperationException("All resource owners must also be included in the resources list.");

            //Check if resources are not deleted
            var validResourceIds = await _userRepository.FilterDeletedUserIds(resourceUserIds);
            if (validResourceIds.Count != resourceUserIds.Count)
                throw new InvalidOperationException("One or more resource users are deleted.");

            //Check if resource owners are not deleted
            var validOwnerIds = await _userRepository.FilterDeletedUserIds(ownerUserIds);
            if (validOwnerIds.Count != ownerUserIds.Count)
                throw new InvalidOperationException("One or more resource owners are deleted.");

            //Check if resources contain atleast one dev && one client||QA or else no one
            var resourceUsers = await _userRepository.GetByIdsAsync(validResourceIds);
            if (validResourceIds.Any())
            {
                bool hasDeveloper = resourceUsers.Any(u => u.Role.Name.Equals("DEVELOPER", StringComparison.OrdinalIgnoreCase));
                bool hasQA = resourceUsers.Any(u => u.Role.Name.Equals("QA", StringComparison.OrdinalIgnoreCase));
                bool hasClient = resourceUsers.Any(u => u.Role.Name.Equals("Client", StringComparison.OrdinalIgnoreCase));

                if (!hasDeveloper || !(hasQA || hasClient))
                    throw new InvalidOperationException("Group must include at least one Developer and either a QA or a Client who acts as a QA or no users at all.");
            }

            //Check if any of the existing ticket are opened for this user
            if (relatedTickets.Any(x => x.Status != "Closed"))
            {
                //no fields other than resource and resource owners can be edited
                var existingGroup = await _groupRepository.GetByIdWithResourcesAsync(id);
                bool isOnlyResourceUpdated = dto.Name == existingGroup.Name && dto.ProjectId == existingGroup.ProjectId;

                //Name of group, client and project cannot be changed until ticket is closed
                if (!isOnlyResourceUpdated)
                    throw new InvalidOperationException("Group details (name/project) cannot be edited until all related tickets are closed.");

                //Only new resources can be added to the group hence restrictions need to be placed for removing resources
                var oldResourceIds = existingGroup.Resources.Select(r => r.UserId).ToList();
                var newResourceIds = dto.Resources.Select(r => r.id).ToList();
                var removedResources = oldResourceIds.Except(newResourceIds).ToList();
                var addedResources = newResourceIds.Except(oldResourceIds).ToList();
                //Check if old resources are not removed
                if (removedResources.Any())
                    throw new InvalidOperationException("You can only add new resources while tickets are open. Removing existing resources is not allowed.");

                var oldResourceOwnerIds = existingGroup.ResourceOwners.Select(r => r.UserId).ToList();
                var newResourceOwnerIds = dto.ResourceOwners.Select(r => r.id).ToList();
                var removedOwnerResources = oldResourceOwnerIds.Except(newResourceOwnerIds).ToList();
                var addedResourceOwners = newResourceOwnerIds.Except(oldResourceOwnerIds).ToList();
                //Check if old resource owners are not removed
                if (removedOwnerResources.Any())
                    throw new InvalidOperationException("Changing existing resource owners is not allowed.");

                var OldClientIds = existinggroup.Clients.Select(c => c.UserId).ToList();
                var newClientIds = dto.Clients.Select(c => c.id).ToList();
                var removedClients = OldClientIds.Except(newClientIds).ToList();
                var addedClients = newClientIds.Except(OldClientIds).ToList();
                //Check if old Client are not removed
                if (removedClients.Any())
                    throw new InvalidOperationException("Changing existing clients is not allowed.");

                var group = new Group
                {
                    Id = id,
                    Name = existinggroup.Name,
                    ProjectId = existinggroup.ProjectId
                };

                await _groupRepository.UpdateAsync(group, newResourceIds, newResourceOwnerIds, newClientIds);

                List<int> tickets = relatedTickets.Where(x => x.Status != "Closed").Select(x=>x.Id).ToList();

                if(addedResourceOwners.Count > 0 || addedResources.Count > 0 || addedClients.Count > 0)
                await AddUserInTicketHistory(tickets, addedResources, addedResourceOwners, addedClients);
            }
            //Check if all of the existing ticket are closed for this user
            else if (relatedTickets.All(x => x.Status == "Closed"))
            {
                //Check if group name is similar to other existing groups
                var existing = await _groupRepository.GetAllAsync();
                if (existing.Any(g => g.Name.ToLower() == dto.Name.ToLower() && g.Id != id))
                    throw new InvalidOperationException("Group name already exists.");
                //One group can only have one project
                if (existing.Any(g => g.Id != id && g.ProjectId == dto.ProjectId))
                    throw new InvalidOperationException("A group for this project already exists.");

                var group = new Group
                {
                    Id = id,
                    Name = dto.Name,
                    ProjectId = dto.ProjectId
                };

                await _groupRepository.UpdateAsync(group, validResourceIds, validOwnerIds, valiedclient);
            }
        }

        public async Task<(bool IsSuccess, string Message)> DeleteAsync(int id)
        {
            var group = await _groupRepository.GetAllAsync();
            var targetGroup = group.FirstOrDefault(g => g.Id == id);

            if (targetGroup == null)
                return (false, "Group not found.");

            bool hasResources = targetGroup.Resources.Any();
            bool hasOwners = targetGroup.ResourceOwners.Any();

            if (hasResources || hasOwners)
                return (false, "Group cannot be deleted as it is linked to one or more users.");

            return await _groupRepository.DeleteAsync(id);
        }

        public async Task AddUserInTicketHistory(List<int> ticketIds, List<int> resourceUserIds, List<int> resourceOwnerIds, List<int> clientIds)
        {
            var allTickets = await _groupRepository.GetAllTicketAsync(ticketIds);
            if (allTickets.IsNullOrEmpty())
                return;

            async Task AddHistory(User user, Ticket ticket, string fromRole, bool isActive, string action, string actionDetail)
            {
                var fromHistory = ticket.TicketHistories.FirstOrDefault(x => x.CurrentlyAtRole == fromRole && x.IsActive);
                if (fromHistory == null) return;

                var obj = new TicketHistory
                {
                    TicketId = ticket.Id,
                    FromUserId = fromHistory.FromUserId,
                    ToUserId = user.Id,
                    CurentlyAt = $"{user.FirstName} {user.LastName}",
                    CurrentlyAtRole = user.Role.Name,
                    IsActive = isActive,
                    ChangedDate = DateTimeOffset.UtcNow,
                    Action = action,
                    ActionDetail = actionDetail
                };

                await _context.TicketHistories.AddAsync(obj);
            }

            if (resourceUserIds.Count > 0)
            {
                var users = await _groupRepository.GetAllUserAsync(resourceUserIds);
                foreach (var user in users)
                {
                    foreach (var ticket in allTickets)
                    {
                        if (ticket.Status == "Open" || ticket.Status == "ReOpen")
                        {
                            await AddHistory(user, ticket, "DEVELOPER", true, "Pending",
                                $"The Ticket is currently pending with {user.FirstName} {user.LastName}.");
                        }
                        else if (ticket.Status == "SendToQA")
                        {
                            var fromHistory = ticket.TicketHistories.FirstOrDefault(x => x.CurrentlyAtRole == "QA" && x.IsActive);
                            var senderUser = await _context.Users.FindAsync(fromHistory?.FromUserId);
                            if (fromHistory != null && senderUser != null)
                            {
                                await AddHistory(user, ticket, "QA", true, "SendToQA",
                                    $"{senderUser.FirstName} {senderUser.LastName} sent the ticket to QA team. Available for all QA members including {user.FirstName} {user.LastName}.");
                            }
                        }
                    }
                }
            }

            if (resourceOwnerIds.Count > 0)
            {
                var owners = await _groupRepository.GetAllUserAsync(resourceOwnerIds); 
                foreach (var owner in owners)
                {
                    foreach (var ticket in allTickets)
                    {
                        var exists = ticket.TicketHistories.Any(x => x.ToUserId == owner.Id || x.FromUserId == owner.Id);
                        if (exists) continue;

                        if (owner.Role.Name == "DEVELOPER")
                        {
                            await AddHistory(owner, ticket, "DEVELOPER", false, "Pending",
                                $"The Ticket is currently pending with {owner.FirstName} {owner.LastName}.");
                        }
                        else if (owner.Role.Name == "QA")
                        {
                            await AddHistory(owner, ticket, "QA", false, "SendToQA",
                                $"{owner.FirstName} {owner.LastName} sent the ticket to QA team. Available for all QA members including {owner.FirstName} {owner.LastName}.");
                        }
                    }
                }
            }

            if (clientIds.Count > 0)
            {
                var clients = await _groupRepository.GetAllUserAsync(clientIds);
                foreach (var client in clients)
                {
                    foreach (var ticket in allTickets.Where(t => t.Status != "Closed"))
                    {
                        var submittedBy = await _context.Users.FindAsync(ticket.TicketSubmittedBy);
                        if (submittedBy == null) continue;

                        var obj = new TicketHistory
                        {
                            TicketId = ticket.Id,
                            FromUserId = client.Id,
                            ToUserId = client.Id,
                            CurentlyAt = $"{client.FirstName} {client.LastName}",
                            CurrentlyAtRole = client.Role.Name,
                            IsActive = true,
                            ChangedDate = DateTimeOffset.UtcNow,
                            Action = "Ticket Created",
                            ActionDetail = $"Ticket submitted by {submittedBy.FirstName} {submittedBy.LastName}."
                        };

                        await _context.TicketHistories.AddAsync(obj);
                    }
                }
            }
            await _context.SaveChangesAsync();
        }
    }
}