#if EMBERKEEP_STUDY || UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using UnityEngine;

namespace Emberkeep
{
    // Plain values only. The writer never touches game objects or PlayerPrefs.
    [Serializable]
    internal sealed class StudyEvent
    {
        public int v=1,seq,mission,stage,book,trial,cleared,best,gear,enemy,eggs,hearts,cooldown,value;
        public long utc,elapsed,play;
        public string id,install,session,version,arm,kind,detail,attempt="",parent="",mode="menu",
            band="unknown",build="cp3",difficulty="route2",source="study";
    }

    internal sealed class StudyJournal
    {
        const int Limit=1024*1024;
        readonly ConcurrentQueue<StudyEvent> queue=new();
        readonly AutoResetEvent wake=new(false);
        readonly string dir;
        volatile bool stop,purge,export;
        int pending,lost,ready;
        internal int ExportResult => Interlocked.Exchange(ref ready,0);
        internal string Snapshot => Path.Combine(dir,"export.ndjson");

        internal StudyJournal(string directory)
        {
            dir=directory;
            new Thread(Write){IsBackground=true,Name="Offline study"}.Start();
        }

        internal void Add(StudyEvent item)
        {
            if(stop) return;
            if(pending>=256 || pending>=200 && item.kind=="performance_sample")
            { Interlocked.Increment(ref lost); return; }
            Interlocked.Increment(ref pending);
            queue.Enqueue(item);
            if(pending>=32) wake.Set();
        }

        internal int TakeLoss() => Interlocked.Exchange(ref lost,0);
        internal void Flush(bool snapshot=false)
        {
            if(stop) return;
            if(snapshot) export=true;
            wake.Set();
        }
        internal void Close(bool erase)
        {
            purge=erase;
            stop=true;
            wake.Set();
        }

        void Commit(string body)
        {
            var tmp=Path.Combine(dir,"batch.tmp");
            File.WriteAllText(tmp,body,new UTF8Encoding(false));
            File.Move(tmp,Path.Combine(dir,Guid.NewGuid().ToString("N")+".batch"));
        }

        void Rotate(bool snapshot)
        {
            var batches=new DirectoryInfo(dir).GetFiles("*.batch").OrderBy(f=>f.LastWriteTimeUtc).ToList();
            long size=batches.Sum(f=>f.Length);
            foreach(var file in batches)
            {
                if(size<=Limit && file.LastWriteTimeUtc>DateTime.UtcNow.AddDays(-45)) break;
                size-=file.Length;
                Interlocked.Add(ref lost,File.ReadLines(file.FullName).Count());
                file.Delete();
            }
            if(!snapshot) return;
            using var output=File.Create(Snapshot);
            foreach(var file in batches)
            {
                if(purge) return;
                using var input=file.OpenRead();
                input.CopyTo(output);
            }
        }

        void Write()
        {
            try
            {
                var body=new StringBuilder();
                while(true)
                {
                    if(!stop && !export && pending<32) wake.WaitOne(5000);
                    if(purge || stop && pending==0) break;
                    if(!export && pending==0) continue;
                    bool snapshot=export;
                    export=false;
                    try
                    {
                        Directory.CreateDirectory(dir);
                        if(!snapshot && File.Exists(Snapshot) && File.GetLastWriteTimeUtc(Snapshot)<DateTime.UtcNow.AddHours(-1))
                            File.Delete(Snapshot);
                        int count=pending;
                        while(count>0 && !purge)
                        {
                            body.Clear();
                            int n=0;
                            while(n<32 && count-->0 && queue.TryDequeue(out var item))
                            {
                                body.Append(JsonUtility.ToJson(item)).Append('\n');
                                Interlocked.Decrement(ref pending);
                                n++;
                            }
                            if(n==0) break;
                            for(int retry=0;!purge;retry++)
                            {
                                try { Commit(body.ToString()); break; }
                                catch(IOException) when(retry<3 && !stop) { Thread.Sleep(100<<retry); }
                                catch { Interlocked.Add(ref lost,n); throw; }
                            }
                        }
                        if(!purge) Rotate(snapshot);
                        if(snapshot && !purge) Interlocked.Exchange(ref ready,1);
                    }
                    catch
                    {
                        if(snapshot) Interlocked.Exchange(ref ready,-1);
                        if(stop) break;
                        Thread.Sleep(500);
                    }
                    if(stop && (purge || pending==0)) break;
                    if(stop && !Directory.Exists(dir)) break;
                }
            }
            finally
            {
                if(purge) { try { if(Directory.Exists(dir)) Directory.Delete(dir,true); } catch { /* Startup sweeps revoked folders. */ } }
            }
        }
    }
}
#endif
