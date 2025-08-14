using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OtelFinder.Models;
using System.Diagnostics;

namespace OtelFinder.Controllers
{
    public class HotelController : Controller
    {
        // API Key buraya eklendi
        private const string ApiKey = "0824df4517mshd1099e357a2c945p18ef25jsnd9493b1151a3";
        private const string ApiHost = "booking-com15.p.rapidapi.com";

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SearchHotel(SearchHotelViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            TempData["checkin"] = model.CheckIn.ToString("yyyy-MM-dd");
            TempData["checkout"] = model.CheckOut.ToString("yyyy-MM-dd");

            string destId = await GetHotelDestIdFromCity(model.City);
            if (string.IsNullOrEmpty(destId))
            {
                return View("Error", new ErrorViewModel
                {
                    RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
                });
            }

            try
            {
                using var client = new HttpClient();
                var request = new HttpRequestMessage
                {
                    Method = HttpMethod.Get,
                    RequestUri = new Uri($"https://{ApiHost}/api/v1/hotels/searchHotels" +
                                         $"?dest_id={destId}" +
                                         $"&search_type=CITY" +
                                         $"&arrival_date={model.CheckIn:yyyy-MM-dd}" +
                                         $"&departure_date={model.CheckOut:yyyy-MM-dd}" +
                                         $"&adults={model.Adults}" +
                                         $"&children_age=0" +
                                         $"&room_qty={model.Rooms}" +
                                         $"&page_number=1" +
                                         $"&languagecode=en-us" +
                                         $"&currency_code=USD"),
                    Headers =
                    {
                        { "x-rapidapi-key", ApiKey },
                        { "x-rapidapi-host", ApiHost },
                    }
                };

                using var response = await client.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    return View("Error", new ErrorViewModel
                    {
                        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
                    });
                }

                var body = await response.Content.ReadAsStringAsync();
                var values = JsonConvert.DeserializeObject<HotelListViewModel>(body);

                var hotels = values?.data?.hotels?.ToList() ?? new List<HotelListViewModel.Hotel>();

                return View(hotels);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"API hata: {ex.Message}");
                return View("Error", new ErrorViewModel
                {
                    RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
                });
            }
        }

        public IActionResult HotelDetails(string hotelName, string imageUrl, string label, string price)
        {
            var model = new HotelDetailViewModel
            {
                name = hotelName,
                photo = imageUrl,
                desc = label,
                price = price
            };
            return View(model);
        }

        private async Task<string> GetHotelDestIdFromCity(string city)
        {
            try
            {
                using var client = new HttpClient();
                var request = new HttpRequestMessage
                {
                    Method = HttpMethod.Get,
                    RequestUri = new Uri($"https://{ApiHost}/api/v1/hotels/searchDestination?query={city}"),
                    Headers =
                    {
                        { "x-rapidapi-key", ApiKey },
                        { "x-rapidapi-host", ApiHost },
                    }
                };

                using var response = await client.SendAsync(request);
                if (!response.IsSuccessStatusCode) return null;

                var body = await response.Content.ReadAsStringAsync();
                var values = JsonConvert.DeserializeObject<DestinationIdViewModel>(body);

                return values?.data?.FirstOrDefault()?.dest_id?.ToString();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"DestId alma hata: {ex.Message}");
                return null;
            }
        }
    }
}
