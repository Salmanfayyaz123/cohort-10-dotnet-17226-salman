using Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Api.Tests.Helpers;

public static class TestDb
{
    // A fresh, empty in-memory database for each test, so tests never affect each other
    public static AppDBContext Create() =>
        new(new DbContextOptionsBuilder<AppDBContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
}