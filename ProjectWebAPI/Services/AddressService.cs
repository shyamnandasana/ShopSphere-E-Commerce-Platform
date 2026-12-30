using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ProjectWebAPI.Data;
using ProjectWebAPI.Models;

namespace ProjectWebAPI.Services
{
    public class AddressService
    {
        private readonly AppDbContext _context;

        public AddressService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Address>> GetUserAddressesAsync(string userId)
        {
            try
            {
                var list = await _context.Addresses
                    .Where(a => a.UserId == userId)
                    .OrderByDescending(a => a.IsDefault)
                    .ToListAsync();

                foreach (var a in list)
                {
                    if (string.IsNullOrEmpty(a.FullAddress))
                    {
                        var parts = new[] { a.AddressLine1, a.AddressLine2, a.City, a.State, a.PinCode }
                            .Where(s => !string.IsNullOrWhiteSpace(s));
                        a.FullAddress = string.Join(", ", parts);
                    }
                    if (string.IsNullOrEmpty(a.PostalCode))
                    {
                        a.PostalCode = a.PinCode ?? "";
                    }
                }

                return list;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching user addresses: {ex.Message}");
                return new List<Address>();
            }
        }

        public async Task<Address?> GetAddressByIdAsync(int addressId, string userId)
        {
            try
            {
                var address = await _context.Addresses
                    .FirstOrDefaultAsync(a => a.AddressId == addressId && a.UserId == userId);

                if (address != null)
                {
                    if (string.IsNullOrEmpty(address.FullAddress))
                    {
                        var parts = new[] { address.AddressLine1, address.AddressLine2, address.City, address.State, address.PinCode }
                            .Where(s => !string.IsNullOrWhiteSpace(s));
                        address.FullAddress = string.Join(", ", parts);
                    }
                    if (string.IsNullOrEmpty(address.PostalCode))
                    {
                        address.PostalCode = address.PinCode ?? "";
                    }
                }

                return address;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching address by ID: {ex.Message}");
                return null;
            }
        }

        public async Task<Address?> CreateAddressAsync(Address address, string userId)
        {
            try
            {
                address.UserId = userId;
                address.CreatedAt = DateTime.UtcNow;

                if (string.IsNullOrEmpty(address.PinCode) && !string.IsNullOrEmpty(address.PostalCode))
                {
                    address.PinCode = address.PostalCode;
                }
                if (string.IsNullOrEmpty(address.AddressLine1))
                {
                    address.AddressLine1 = address.FullAddress.Length > 200 ? address.FullAddress.Substring(0, 200) : address.FullAddress;
                }

                // If marked as default, unset other defaults
                if (address.IsDefault)
                {
                    var existingDefaults = await _context.Addresses
                        .Where(a => a.UserId == userId && a.IsDefault)
                        .ToListAsync();

                    foreach (var item in existingDefaults)
                    {
                        item.IsDefault = false;
                    }
                }
                else
                {
                    bool hasAddresses = await _context.Addresses.AnyAsync(a => a.UserId == userId);
                    if (!hasAddresses)
                    {
                        address.IsDefault = true;
                    }
                }

                _context.Addresses.Add(address);
                await _context.SaveChangesAsync();
                return address;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating address: {ex.Message}");
                return null;
            }
        }

        public async Task<Address?> UpdateAddressAsync(int addressId, Address updated, string userId)
        {
            try
            {
                var existing = await _context.Addresses
                    .FirstOrDefaultAsync(a => a.AddressId == addressId && a.UserId == userId);

                if (existing == null) return null;

                existing.FullAddress = updated.FullAddress;
                existing.Landmark = updated.Landmark;
                existing.Latitude = updated.Latitude;
                existing.Longitude = updated.Longitude;
                existing.City = updated.City;
                existing.State = updated.State;
                existing.PostalCode = updated.PostalCode;
                existing.PinCode = updated.PostalCode;
                existing.FullName = updated.FullName;
                existing.PhoneNumber = updated.PhoneNumber;
                existing.AddressLine1 = updated.FullAddress.Length > 200 ? updated.FullAddress.Substring(0, 200) : updated.FullAddress;

                if (updated.IsDefault && !existing.IsDefault)
                {
                    var otherDefaults = await _context.Addresses
                        .Where(a => a.UserId == userId && a.AddressId != addressId && a.IsDefault)
                        .ToListAsync();

                    foreach (var item in otherDefaults)
                    {
                        item.IsDefault = false;
                    }
                    existing.IsDefault = true;
                }

                await _context.SaveChangesAsync();
                return existing;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating address: {ex.Message}");
                return null;
            }
        }

        public async Task<bool> DeleteAddressAsync(int addressId, string userId)
        {
            try
            {
                var address = await _context.Addresses
                    .FirstOrDefaultAsync(a => a.AddressId == addressId && a.UserId == userId);

                if (address == null) return false;

                _context.Addresses.Remove(address);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting address: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> SetDefaultAddressAsync(int addressId, string userId)
        {
            try
            {
                var target = await _context.Addresses
                    .FirstOrDefaultAsync(a => a.AddressId == addressId && a.UserId == userId);

                if (target == null) return false;

                var userAddresses = await _context.Addresses
                    .Where(a => a.UserId == userId)
                    .ToListAsync();

                foreach (var addr in userAddresses)
                {
                    addr.IsDefault = (addr.AddressId == addressId);
                }

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error setting default address: {ex.Message}");
                return false;
            }
        }
    }
}
