using KaroSmart.Core.Models;
using Microsoft.Data.Sqlite;

namespace KaroSmart.Data.Repositories;

public sealed class SupplierRepository
{
    public void Upsert(Supplier s) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO suppliers(id, name, contact_person, phone, email, address, active)
            VALUES ($id, $name, $contact, $phone, $email, $addr, $active)
            ON CONFLICT(id) DO UPDATE SET name=excluded.name, contact_person=excluded.contact_person,
                phone=excluded.phone, email=excluded.email, address=excluded.address, active=excluded.active;
            """;
        cmd.Parameters.AddWithValue("$id", s.Id);
        cmd.Parameters.AddWithValue("$name", s.Name);
        cmd.Parameters.AddWithValue("$contact", s.ContactPerson);
        cmd.Parameters.AddWithValue("$phone", s.Phone);
        cmd.Parameters.AddWithValue("$email", s.Email);
        cmd.Parameters.AddWithValue("$addr", s.Address);
        cmd.Parameters.AddWithValue("$active", s.Active ? 1 : 0);
        cmd.ExecuteNonQuery();
    });

    public List<Supplier> ListAll() => Database.Instance.Read(conn =>
    {
        var list = new List<Supplier>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, name, contact_person, phone, email, address, active FROM suppliers ORDER BY name;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Supplier
            {
                Id = r.GetString(0),
                Name = r.GetString(1),
                ContactPerson = r.GetString(2),
                Phone = r.GetString(3),
                Email = r.GetString(4),
                Address = r.GetString(5),
                Active = r.GetInt32(6) != 0
            });
        return list;
    });

    public bool Delete(string id) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM suppliers WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        return cmd.ExecuteNonQuery() > 0;
    });
}
