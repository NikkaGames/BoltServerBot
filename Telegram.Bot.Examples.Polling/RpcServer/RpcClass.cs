using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Axlebolt.RpcSupport.Protobuf;

namespace StandRiseServer.RpcServer
{
    public abstract class RpcClass
    {
        public UserService _user;
        public RpcClass(UserService user)
        {
            _user = user;
        }
        public static async Task Async(Action action)
        {
            var task = Task.Factory.StartNew(action);
            await task;
        }

        public virtual async Task InvokeAsync(RpcRequest request)
        {
            await Async(() => Invoke(request));
        }
        public abstract void Invoke(RpcRequest request);
    }
}
