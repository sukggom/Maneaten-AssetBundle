using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;

/**
 * 
 * 
 */

namespace UG.Framework.Editor
{
    [Serializable]
    public class UAssetBundleInfo
    {
        public string AssetBundleName;

        public string[] AssetPaths;

        public bool Encrypted;

        public bool Compressed;


        public UAssetBundleInfo(string InAssetBundleName, string[] InAssetPaths, bool InCompressed, bool InEncrypted)
        {
            AssetBundleName = InAssetBundleName;
            AssetPaths = InAssetPaths;
            Encrypted = InEncrypted;
            Compressed = InCompressed;
        }
    }

    public class UEditorAssetBundleBuilder
    {
        List<AssetBundleBuild> AssetBundleBuildList = new List<AssetBundleBuild>();

        const int bufferSize = 64 * 1024;

        public string ResourceRoot = null;

        public string OutputRoot = null;

        private string Extension = string.Empty;


        private Dictionary<string, UAssetBundleInfo> AssetMap = new Dictionary<string, UAssetBundleInfo>();

        private List<UAssetBundleInfo> OrderedBundle = new List<UAssetBundleInfo>();

        private HashSet<string> ExportTypes = null;

        private HashSet<Type> CheckTypes = null;

        private UBundleDatabase Database = null;

        private UEditorBundleDatabase EditorDatabase = new UEditorBundleDatabase();

        //각각 뺼수도 있지만 그건 그때, Folder를 구조체로 바꾸면 된다
        private bool Compressed = false;
        private bool Encrypted = false;
        private bool CheckAsset = false;

        public UEditorAssetBundleBuilder(string InResourceRoot
            , string InOutputRoot
            , string InOutputExtension
            , bool InCompressed
            , bool InEncrypt
            , bool InCheckAsset
            , string[] InExportTypes
            , Type[] InCheckTypes)
        {
            Compressed = InCompressed;
            Encrypted = InEncrypt;
            CheckAsset = InCheckAsset;
            //BundleRoot = FileFacade.CombinePath(Application.dataPath, "../", true);
            //OutputRoot = HBundlePath.GetBundleRootPath();

            ResourceRoot = InResourceRoot;
            OutputRoot = InOutputRoot;
            Extension = InOutputExtension;

            ExportTypes = null == InExportTypes ? new HashSet<string>() : new HashSet<string>(InExportTypes);
            CheckTypes = null == InCheckTypes ? new HashSet<Type>() : new HashSet<Type>(InCheckTypes);

            Database = new UBundleDatabase();
        }

        //FileList가 FolderList안에서 검색하다가 발견되면 해당파일은 폴더에서 수집한 목록에서 제외 시킨다.
        public bool Build(string InManifestName
            , string InDatabaseName
            , string[] InFileList
            , string[] InFolderList
            , string InMarkingFileName
            , string[] InExcludedExtensions
            , bool forceRebuild
            , BuildTarget InBuildTarget)
        {
            ULogger.Log("AssetBundleBuild Start");

            AssetBundleBuildList.Clear();

            CollectFiles(ResourceRoot, InFileList, InMarkingFileName, InExcludedExtensions, Encrypted, CheckAsset);
            CollectDirectories(ResourceRoot, InFileList, InFolderList, InMarkingFileName, InExcludedExtensions, Encrypted, CheckAsset);

            double TotalStartTime = EditorApplication.timeSinceStartup;

            // AssetBundleBuildGroupList, AssetBundleLink 구성.
            foreach (UAssetBundleInfo BundleItem in OrderedBundle)
            {
                List<string> AssetNames = new List<string>();
                for (int index = 0; index < BundleItem.AssetPaths.Length; index++)
                {
                    string AssetFilePath = BundleItem.AssetPaths[index];
                    
                    if (string.IsNullOrEmpty(AssetFilePath) == true)
                    {
                        ULogger.Error(
                            "Invalid filename " +
                            BundleItem.AssetBundleName + " " +
                            index + "/" +
                            BundleItem.AssetPaths.Length);
                        continue;
                    }
                    
                    AssetNames.Add(AssetFilePath);
                }

                AssetBundleBuild NewAssetBundleBuild = new AssetBundleBuild();
                NewAssetBundleBuild.assetBundleName = BundleItem.AssetBundleName;
                NewAssetBundleBuild.assetNames = AssetNames.ToArray();
                AssetBundleBuildList.Add(NewAssetBundleBuild);
            }


            ULogger.Log(string.Format("build AssetBundle"));

            AssetDatabase.Refresh();

            if (Directory.Exists(OutputRoot) == false)
            {
                Directory.CreateDirectory(OutputRoot);
            }

            BuildAssetBundleOptions BuildOption =
                BuildAssetBundleOptions.DeterministicAssetBundle |
                BuildAssetBundleOptions.StrictMode |
                BuildAssetBundleOptions.DisableLoadAssetByFileName;

            if (forceRebuild == true)
            {
                ULogger.Error("forceRebuild");

                BuildOption = BuildOption | BuildAssetBundleOptions.ForceRebuildAssetBundle;
            }

            if (Compressed == false)
            {
                ULogger.Log("<color=#FF0000>no Compressed</color>");

                BuildOption = BuildOption | BuildAssetBundleOptions.UncompressedAssetBundle;
            }
            else
            {
                ULogger.Log("<color=#00FF00>Compressed</color>");

                BuildOption = BuildOption | BuildAssetBundleOptions.ChunkBasedCompression;
            }

            AssetBundleManifest Manifest = null;

            if (AssetBundleBuildList.Count > 0)
            {
                double BuildStartTime = EditorApplication.timeSinceStartup;

                Manifest = BuildPipeline.BuildAssetBundles(
                    OutputRoot, AssetBundleBuildList.ToArray(), BuildOption, InBuildTarget);
                if (Manifest == null)
                {
                    ULogger.Error("Error BuildAssetBundles");
                    return false;
                }

                ULogger.ForceLog("BuildAssetBundles time = " + (EditorApplication.timeSinceStartup - BuildStartTime).ToString());

            }

            string GenAssetBundles = OutputRoot + UnityEditor.EditorUserBuildSettings.activeBuildTarget;
            string NewAssetBundles = OutputRoot + InManifestName;

            if (System.IO.File.Exists(NewAssetBundles) == true)
            {
                ULogger.ForceLog("Delete old assetBundles file");

                System.IO.File.Delete(NewAssetBundles);
            }

            if (System.IO.File.Exists(GenAssetBundles) == true)
            {
                ULogger.ForceLog("Create new assetBundles file");

                System.IO.File.Copy(GenAssetBundles, NewAssetBundles);
            }
            else
            {
                ULogger.ForceLog("Not found file : AssetBundles");
            }

        /* FIXME : 카피기능.
        foreach (CopyInfo copyInfo in copyList)
        {
            for ( int index = 0, maxIndex = copyInfo.CopyFrom.Length; index < maxIndex; index++ )
            {
                string source = this.BundleRoot + copyInfo.CopyFrom[ index ];
                string target = this.OutputRoot + copyInfo.CopyTo[ index ];

                ULogger.Log( "copy " + source + "  to  " + target );

                makeSurePathExist( target );
                System.IO.File.Delete( target );
                System.IO.File.Copy( source, target );
            }

            ++countFileAsset;
        }
        */

            bool Result = EditorDatabase.Save(OutputRoot, InManifestName, InDatabaseName, Database, Manifest);

            ULogger.ForceLog("Build time = " + (EditorApplication.timeSinceStartup - TotalStartTime).ToString());

            if (Result)
            {
                ULogger.ForceLog(string.Format("<color=#00FF00>Build Success!</color>"));

                return true;
            }
            else
            {
                ULogger.ForceLog(string.Format("<color=#FF0000>Build Fail!</color>"));

                return false;
            }


        }

        public void SaveListFile(string InPreText, string InOutPath, string InVersion)
        {
            AssetBundleBuildList.Clear();

            // AssetBundleBuildGroupList, AssetBundleLink 구성.
            foreach (UAssetBundleInfo BundleItem in OrderedBundle)
            {
                List<string> AssetNames = new List<string>();
                for (int index = 0; index < BundleItem.AssetPaths.Length; index++)
                {
                    string AssetFilePath = BundleItem.AssetPaths[index];

                    if (string.IsNullOrEmpty(AssetFilePath) == true)
                    {
                        ULogger.Error(
                            "Invalid filename " +
                            BundleItem.AssetBundleName + " " +
                            index + "/" +
                            BundleItem.AssetPaths.Length);
                        continue;
                    }

                    AssetNames.Add(AssetFilePath);
                }

                AssetBundleBuild NewAssetBundleBuild = new AssetBundleBuild();
                NewAssetBundleBuild.assetBundleName = BundleItem.AssetBundleName;
                NewAssetBundleBuild.assetNames = AssetNames.ToArray();
                AssetBundleBuildList.Add(NewAssetBundleBuild);
            }


            StreamWriter FileStream = System.IO.File.CreateText(InOutPath);

            for (int i = 0; i < AssetBundleBuildList.Count; ++i)
            {
                FileStream.Write(InPreText + AssetBundleBuildList[i].assetBundleName + "\n");
            }

            FileStream.Close();
        }

        private void CollectFiles(string InRootPath, string[] InFileList, string InMarkingFileName, string[] InExcludeExtensions, bool IsEncrypted, bool bCheckAsset)
        {
            List<string> IncludeFileList = new List<string>();

            for (int i = 0; i < InFileList.Length; ++i)
            {
                IncludeFileList.Clear();
                
                string FileName = GetBundleRelativePath(InRootPath + InFileList[i], InRootPath);

                if (CheckExcludeFile(FileName, InMarkingFileName, InExcludeExtensions))
                {
                    continue;
                }
                
                if (ExportTypes.Count <= 0 || ExportTypes.Contains(FileName) == true)
                {
                    IncludeFileList.Add(FileName);
                }

                if (IncludeFileList.Count > 0)
                {
                    string FinalName = System.IO.Path.ChangeExtension(FileName, Extension);

                    AddAssetBundleInfo(FinalName
                        , IncludeFileList.ToArray()
                        , Compressed
                        , IsEncrypted
                        , bCheckAsset);
                }
            }
        }

        private void CollectDirectories(string InRootPath, string[] InFileList, string[] InDirectories, string InMarkingFileName, string[] InExcludeExtensions, bool IsEncrypted, bool bCheckAsset)
        {
            HashSet<string> Files = new HashSet<string>(InFileList);

            for (int FolderIndex = 0; FolderIndex < InDirectories.Length; ++FolderIndex)
            {
                string FullPathFolderName = InRootPath + InDirectories[FolderIndex];
                if (System.IO.Directory.Exists(FullPathFolderName) == false)
                {
                    ULogger.Error("Folder Not Found " + FullPathFolderName);
                    continue;
                }

                List<string> IncludeFileList = new List<string>();

                foreach (string FileNameItem in UFileFacade.GetAllFiles(FullPathFolderName, 8))
                {
                    string FileName =
                        GetBundleRelativePath(FileNameItem, InRootPath);

                    if (CheckExcludeFile(FileName, InMarkingFileName, InExcludeExtensions))
                    {
                        continue;
                    }
                        
                    if (!Files.Contains(FileName) && ExportTypes.Count <= 0 || ExportTypes.Contains(FileName) == true)
                    {
                        IncludeFileList.Add(FileName);
                    }
                }

                AddAssetBundleInfo(InDirectories[FolderIndex] + Extension
                    , IncludeFileList.ToArray()
                    , Compressed
                    , IsEncrypted
                    , bCheckAsset);
            }
        }


        private void CheckAssets(string InAssetPath)
        {
            string[] DependenciesAssets = AssetDatabase.GetDependencies(InAssetPath, true);

            List<string> AssetList = new List<string>(DependenciesAssets);
            AssetList.Add(InAssetPath);

            for (int AssetIndex = 0; AssetIndex < AssetList.Count; ++AssetIndex)
            {
                string AssetName = AssetList[AssetIndex];

                string Extension = Path.GetExtension(AssetName);
                if (Extension.Equals(".prefab", StringComparison.InvariantCultureIgnoreCase) == true)
                {
                    UnityEngine.Object AssetObject = AssetDatabase.LoadMainAssetAtPath(AssetName);

                    GameObject AssetGameObject = AssetObject as GameObject;
                    if (AssetGameObject != null)
                    {
                        Component[] Components = AssetGameObject.GetComponentsInChildren<Component>(true);
                        for (int i = 0; i < Components.Length; ++i)
                        {
                            Component CurrentComponent = Components[i];

                            if (CurrentComponent == null)
                            {
                                ULogger.Error("Missing Component  -  Asset:" + AssetName);
                            }
                            else
                            {
                                // 컴포넌트에 레퍼런스 연결이 잘못된것 검출.
                                SerializedObject CurrentSerializedObject = new SerializedObject(CurrentComponent);
                                SerializedProperty CurrentSerializedProperty = CurrentSerializedObject.GetIterator();
                                while (CurrentSerializedProperty.NextVisible(true))
                                {
                                    if (CurrentSerializedProperty.propertyType == SerializedPropertyType.ObjectReference)
                                    {
                                        if (CurrentSerializedProperty.objectReferenceValue == null &&
                                            CurrentSerializedProperty.objectReferenceInstanceIDValue != 0)
                                        {
                                            ULogger.Error(
                                                "Missing reperence - Asset:" + AssetName +
                                                "  Component type :" + CurrentComponent.GetType().Name +
                                                "  Property Name :" + ObjectNames.NicifyVariableName(CurrentSerializedProperty.name));
                                        }
                                    }
                                }

                                Renderer RendererComponent = CurrentComponent as Renderer;
                                if (RendererComponent)
                                {
                                    if (CurrentComponent as TrailRenderer ||
                                        CurrentComponent as ParticleSystemRenderer ||
                                        CurrentComponent as LineRenderer)
                                    {
                                        if (RendererComponent.lightProbeUsage != UnityEngine.Rendering.LightProbeUsage.Off)
                                        {
                                            ULogger.Error("lightProbeUsage != UnityEngine.Rendering.LightProbeUsage.Off " + AssetName);
                                        }

                                        if (RendererComponent.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off)
                                        {
                                            ULogger.Error("shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off " + AssetName);
                                        }
                                    }

                                    if (RendererComponent.reflectionProbeUsage != UnityEngine.Rendering.ReflectionProbeUsage.Off)
                                    {
                                        ULogger.Error("reflectionProbeUsage != UnityEngine.Rendering.ReflectionProbeUsage.Off " + AssetName);
                                    }

                                    if (RendererComponent.lightProbeUsage != UnityEngine.Rendering.LightProbeUsage.Off)
                                    {
                                        ULogger.Error("lightProbeUsage != UnityEngine.Rendering.LightProbeUsage.Off " + AssetName);
                                    }
                                }

                                UBaseBehaviour BaseBehaviour = CurrentComponent as UBaseBehaviour;
                                if (BaseBehaviour)
                                {
                                    if (BaseBehaviour.enabled == false)
                                    {
                                        ULogger.Error("BaseBehaviour.enabled == false " + AssetName);
                                    }
                                }

                                //AudioController audioController = CurrentComponent as AudioController;
                                //if (audioController)
                                //{
                                //    const float maxAudioLength = 10.0f;
                                //    const string categoryName = "Music";  //검사할 카테고리대상

                                //    foreach (AudioCategory cat in audioController.AudioCategories)
                                //    {
                                //        if (string.Equals(cat.Name, categoryName))
                                //        {
                                //            foreach (AudioItem aitem in cat.AudioItems)
                                //            {
                                //                foreach (AudioSubItem audioSubItem in aitem.subItems)
                                //                {
                                //                    AudioClip audioClip = audioSubItem.Clip;
                                //                    if (null == audioClip)
                                //                    {
                                //                        ULogger.LogError("audioClip is Null ObjectName = " + AssetGameObject.ToString() + " ItemName = " + aitem.Name);
                                //                    }
                                //                    else if (audioClip.loadType != UnityEngine.AudioClipLoadType.Streaming)
                                //                    {
                                //                        ULogger.LogError("audioClip.loadType != UnityEngine.AudioClipLoadType.Streaming " + audioClip.name);
                                //                    }
                                //                }
                                //            }
                                //        }
                                //        else
                                //        {
                                //            foreach (AudioItem aitem in cat.AudioItems)
                                //            {
                                //                foreach (AudioSubItem audioSubItem in aitem.subItems)
                                //                {
                                //                    AudioClip audioClip = audioSubItem.Clip;
                                //                    if (null == audioClip)
                                //                    {
                                //                        ULogger.LogError("audioClip is Null ObjectName = " + AssetGameObject.ToString() + " ItemName = " + aitem.Name);
                                //                    }
                                //                    else if (audioClip.length > maxAudioLength)
                                //                    {
                                //                        ULogger.LogError(string.Format("audioClip.length over {0} this audioClip.length = {1} this audioClip.name = {2}", maxAudioLength, audioClip.length, audioClip.name));
                                //                    }
                                //                }
                                //            }
                                //        }
                                //    }
                                //}

                                // 사용하기로 정한 Component외 다른 Component 타입은 오류처리.
                                // 필요한 새로운 component 타입이 있을경우 논의를 통해 추가.
                                {
                                    if (CheckTypes.Count > 0 && !CheckTypes.Contains(CurrentComponent.GetType()))
                                    {
                                        bool HasError = true;

                                        if (HasError)
                                        {
                                            ULogger.Error("[ Invalid commponent type ]  -  Asset:" + AssetName + " Type:" + CurrentComponent.GetType());
                                        }
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        ULogger.Error("Invalid GameObject  -  Asset:" + AssetName);
                    }
                }
            }
        }

        private UAssetBundleInfo AddAssetBundleInfo(string InAssetBundleName,
                                                  string[] InAssetPaths,
                                                  bool Compressed,
                                                  bool IsEncrypted,
                                                  bool IsCheckAsset)
        {
            UAssetBundleInfo NewAssetBundleInfo =
                new UAssetBundleInfo(InAssetBundleName, InAssetPaths, Compressed, IsEncrypted);

            if (AssetMap.ContainsKey(InAssetBundleName) == true)
            {
                ULogger.Error("Duplicate BundleName " + InAssetBundleName);
                return null;
            }

            OrderedBundle.Add(NewAssetBundleInfo);

            AssetMap.Add(InAssetBundleName, NewAssetBundleInfo);

            int BundleIndex = EditorDatabase.AddBundleForAssetBuild(Database, InAssetBundleName);
            if (BundleIndex >= 0)
            {
                for (int Index = 0; Index < InAssetPaths.Length; ++Index)
                {
                    if (ExportTypes.Count <= 0 || ExportTypes.Contains(InAssetPaths[Index]))
                    {
                        if (IsCheckAsset == true)
                        {
                            CheckAssets(InAssetPaths[Index]);
                        }

                        EditorDatabase.AddAssetForAssetBuild(Database, BundleIndex, InAssetPaths[Index]);
                    }
                }
            }

            return NewAssetBundleInfo;
        }

        private string GetBundleRelativePath(string FullPath, string BundleRoot)
        {
            if (string.CompareOrdinal(FullPath, 0, BundleRoot, 0, BundleRoot.Length) != 0)
            {
                throw new System.Exception("Invalid Path for Bundle " + FullPath);
            }

            string RelativePath = FullPath.Substring(BundleRoot.Length);
            return RelativePath.Replace('\\', '/');
        }

        private bool CheckExcludeFile(string InFileName, string InMarkingFileName, string[] InExcludeExtensions)
        {
            if (!string.IsNullOrEmpty(InMarkingFileName) && InFileName.Contains(InMarkingFileName))
            {
                return true;
            }

            if (InExcludeExtensions != null && InExcludeExtensions.Length > 0)
            {
                string FileExtension = Path.GetExtension(InFileName);
                FileExtension = FileExtension.ToLower();
                for (int i = 0; i < InExcludeExtensions.Length; ++i)
                {
                    if (FileExtension.Equals(InExcludeExtensions[i]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}