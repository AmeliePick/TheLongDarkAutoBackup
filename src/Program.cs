/*
# ============================ #
#      by AmeliePick. 2022     #
#     github.com/AmeliePick    #
#      updated by Maxwell      #
#  github.com/MaxwellTheSecond #
# ============================ #
*/

namespace TheLongDarkAutoBackup
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            Saver saver = new Saver();
            await saver.Start();
        }
    }
}
