using System.Collections.Generic;
using System.Linq;
using IAICertification.Models;

namespace IAICertification.Repositories
{

	public class DocumentTypeRepository : BaseRepository<DocumentType>
	{
		private static DocumentTypeRepository instance;

		public static DocumentTypeRepository GetInstance()
		{
			return instance ?? (instance = new DocumentTypeRepository());
		}

		public List<DocumentType> Get(List<int> ids)
		{
			return Get((DocumentType x) => ids.Contains(x.Id)).ToList();
		}
	}
}
