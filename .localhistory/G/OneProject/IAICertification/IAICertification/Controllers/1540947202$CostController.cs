using IAICertification.ActionFilters;
using IAICertification.Constants;
using IAICertification.Models;
using IAICertification.Repositories;
using IAICertification.ViewModels.Cost;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace IAICertification.Controllers
{
    public class CostController : BaseController
    {
        private DocumentTypeRepository documentTypeRepository;
        private CostRepository costRepository;
        private CourseRepository courseRepository;
        private MembershipStatusRepository memberStatusRepository;
        private MembershipTypeRepository memberTypeRepository;
        private CertificationRepository certificationRepository;
        private PacketCostRepository packetCostRepository;

        public CostController()
        {
            documentTypeRepository = DocumentTypeRepository.GetInstance();
            costRepository = CostRepository.GetInstance();
            courseRepository = CourseRepository.GetInstance();
            memberStatusRepository = MembershipStatusRepository.GetInstance();
            memberTypeRepository = MembershipTypeRepository.GetInstance();
            certificationRepository = CertificationRepository.GetInstance();
            packetCostRepository = PacketCostRepository.GetInstance();
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Index()
        {
            IndexViewModel data = new IndexViewModel
            {
                Costs = packetCostRepository.Get()
            };

            return View(data);
        }


        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Index(IndexViewModel data)
        {
            if (ModelState.IsValid)
            {
                if (data.Ids.Where(t => t.Value).Count() > 0)
                {
                    Session[Key.COST_IDS] = data.Ids.Where(t => t.Value)
                                        .ToDictionary(t => t.Key, t => t.Value);
                    return ResponseJson("redirect", Url.Action("Edit"));
                }
            };

            return ResponseJson("redirect", Url.Action("Index"));
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Create()
        {
            CreateViewModel data = new CreateViewModel()
            {
                Courses = courseRepository.Get(),
                MembershipStatus = memberStatusRepository.Get(),
                MembershipType = memberTypeRepository.Get(),
                Certifications = certificationRepository.Get()
            };
            return View(data);
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Create(PacketCost data)
        {
            Certification certification = certificationRepository.Find(data.CertificationId);

            if (IsExists(data.CertificationId, data.ValidFrom))
                return ResponseJson("error", "Biaya sertifikasi " + certification.Name + " sudah ada dan masi aktif");

            packetCostRepository.Add(data);
            return ResponseJson("successAndRedirect", "Biaya Sertifikasi telah disimpan", Url.Action("Index"));
        }

        [AuthorizeUser(Type = "Admin")]
        public bool IsExists(int CertificationId, DateTime StartDate)
        {
            return packetCostRepository.Get(x =>
                x.CertificationId == CertificationId &&
                (x.ValidTo == null || x.ValidTo >= StartDate)
            ).Count() > 0;
        }

        [AuthorizeUser(Type = "Admin")]
        public bool IsExistsForEdit(PacketCost data)
        {
            return packetCostRepository.Get(x =>
                x.Id != data.Id &&
                x.CertificationId == data.CertificationId &&
                (x.ValidTo == null || (x.ValidTo >= data.ValidFrom && x.ValidFrom <= data.ValidTo))
            ).Count() > 0;
        }

        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit()
        {
            if (Session[Key.COST_IDS] != null)
            {
                Dictionary<int, bool> ids = (Dictionary<int, bool>)Session[Key.COST_IDS];
                List<PacketCost> packetCost = packetCostRepository.Get(ids.Select(x => x.Key).ToList());

                EditViewModel data = new EditViewModel()
                {
                    PacketCosts = packetCost,
                    MembershipStatus = memberStatusRepository.Get(),
                    Certifications = certificationRepository.Get()
                };
                return View(data);
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Edit(PacketCost data)
        {
            Certification certification = certificationRepository.Find(data.CertificationId);

            if (IsExistsForEdit(data))
                return ResponseJson("error", "Biaya sertifikasi " + certification.Name + " sudah ada dan masi aktif");

            PacketCost pc = packetCostRepository.Find(data.Id);

            foreach (var item in packetCostRepository.Find(data.Id).PacketCostDetails.ToList())
            {
                if (data.PacketCostDetails.Where(x => x.PacketCostId == item.PacketCostId && x.MembershipTypeId == item.MembershipTypeId).Count() <= 0)
                {
                    packetCostRepository.Find(data.Id).PacketCostDetails.Remove(item);
                    packetCostRepository.RemoveDetail(item);
                }
                else
                {
                    PacketCostDetail detail = data.PacketCostDetails.Where(x => x.PacketCostId == item.PacketCostId
                                                    && x.MembershipTypeId == item.MembershipTypeId).FirstOrDefault();

                    detail.MembershipTypeId = item.MembershipTypeId;
                    detail.Amount = item.Amount;

                    packetCostRepository.UpdateDetail(item);
                }
            }

            foreach (var item in costRepository.Get().ToList())
            {
                if (data.Costs.Where(x => x.Id == item.Id).Count() <= 0)
                {
                    Cost c = costRepository.Find(item.Id);
                    costRepository.Delete(c);
                }
                else
                {
                    Cost temp = data.Costs.Where(x => x.Id == item.Id).FirstOrDefault();

                    item.CourseId = temp.CourseId;
                    item.MembershipStatusId = temp.MembershipStatusId;
                    item.MembershipTypeId = temp.MembershipTypeId;
                    item.Amount = temp.Amount;

                    costRepository.Update(temp);
                }
            }

            foreach (var item in data.Costs.ToList())
            {
                if (costRepository.Get(x => x.Id == item.Id).Count() <= 0)
                    costRepository.Add(item);
            }

            foreach (var item in data.PacketCostDetails.ToList())
            {
                if (packetCostRepository.GetDetail(x => x.PacketCostId == item.PacketCostId
                                                && x.MembershipTypeId == item.MembershipTypeId).Count() <= 0)
                    packetCostRepository.Find(data.Id).PacketCostDetails.Add(item);
            }

            packetCostRepository.Update()
            return ResponseJson("successAndRedirect", "Biaya Sertifikasi telah diubah", Url.Action("Index"));
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult Delete(IndexViewModel data)
        {
            if (ModelState.IsValid)
            {
                if (data.Ids.Where(t => t.Value).Count() > 0)
                {
                    Dictionary<int, bool> ids =
                        data.Ids.Where(t => t.Value)
                            .ToDictionary(t => t.Key, t => t.Value);

                    foreach (var item in ids)
                    {
                        PacketCost pc = packetCostRepository.Find(item.Key);

                        foreach (var c in pc.Costs.ToList())
                        {
                            costRepository.Delete(c);
                        }

                        packetCostRepository.Delete(pc);
                    }
                }
            };

            return ResponseJson("successAndRedirect", "Biaya Sertifikasi telah dihapus", Url.Action("Index"));
        }

        [HttpPost]
        [AuthorizeUser(Type = "Admin")]
        public ActionResult GetByCourse(int id)
        {
            List<Cost> costs = costRepository.Get(x => x.CourseId == id &&
                        x.PacketCost.ValidFrom <= DateTime.Now &&
                        (x.PacketCost.ValidTo == null || x.PacketCost.ValidTo >= DateTime.Now))
                        .Select(x => new Cost
                        {
                            Course = new Course { Name = x.Course.Name },
                            MembershipType = new MembershipType { Name = x.MembershipType.Name },
                            MembershipStatu = new MembershipStatu { Name = x.MembershipStatu.Name },
                            Amount = x.Amount
                        })
                        .ToList();

            return ResponseJson("success", JsonSerialize(costs));
        }
    }
}