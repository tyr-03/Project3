public interface ISaveData<TSaveData> where TSaveData : class  
{
    public void ApplyData(TSaveData data);

}
