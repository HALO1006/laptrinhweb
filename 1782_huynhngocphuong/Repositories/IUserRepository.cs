using _1782_huynhngocphuong.Models;

namespace _1782_huynhngocphuong.Repositories
{
    public interface IUserRepository
    {
        IEnumerable<User> GetAll();
        User GetById(int id);
        void Add(User user);
        void Update(User user);
        void Delete(int id);
        User? GetByEmail(string email);
    }
}
