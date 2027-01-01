#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OneStarMaker.Editor.Build.Content
{
    /// <summary>
    /// <see cref="ContentUnitRelease.Run(BuildContentRequest, string)"/> の止まった段。値の順は契約にしない（整数で比べない）。
    /// </summary>
    public enum ContentUnitReleaseState
    {
        /// <summary>build・publish・head の全ての段を終えた。取得元の head は今回の revision を指す。</summary>
        Released,
        /// <summary>publish できない呼び出しを build の前に拒んだ。build も公開もせず、取得元の root に何も作らない。</summary>
        Rejected,
        /// <summary>build が成功しなかった（失敗の結果か、build の段の例外）。publish も head もしない。</summary>
        BuildFailed,
        /// <summary>publish が失敗した。head は書かない（先に公開した単位は索引から指されない公開物として残りうる）。</summary>
        PublishFailed,
        /// <summary>head の書き込みが失敗した。公開物は残し、head は書き手の契約どおり前のまま（戻せなかった時は <see cref="ContentUnitReleaseResult.Failure"/> の診断にある）。</summary>
        HeadFailed,
    }

    /// <summary>
    /// 単位に分けた revision を出した結果。欄は到達した段の成果物だけを持ち、到達しなかった段の欄は null。
    /// <see cref="Reason"/> は人が読む文で、分岐には <see cref="State"/> を使う。
    /// </summary>
    public sealed class ContentUnitReleaseResult
    {
        internal ContentUnitReleaseResult(ContentUnitReleaseState state, string reason, BuildContentResult? build,
            ContentUnitPublishResult? published, ContentOriginHeadWriteResult? head, Exception? failure)
        {
            State = state; Reason = reason; Build = build; Published = published; Head = head; Failure = failure;
        }

        public ContentUnitReleaseState State { get; }
        public string Reason { get; }
        /// <summary>build の段の結果。<see cref="ContentUnitReleaseState.Rejected"/> と、build の段が例外で止まった時は null。</summary>
        public BuildContentResult? Build { get; }
        /// <summary>publish の結果（<see cref="ContentUnitReleaseState.HeadFailed"/> と <see cref="ContentUnitReleaseState.Released"/> の時だけ）。</summary>
        public ContentUnitPublishResult? Published { get; }
        /// <summary>head の書き込みの結果（<see cref="ContentUnitReleaseState.Released"/> の時だけ）。<c>Diagnostics</c> は後片付けの失敗で成否を変えない。</summary>
        public ContentOriginHeadWriteResult? Head { get; }
        /// <summary>止まった段の例外（包み直さない同じ instance）。head の段なら書き手の診断（戻せなかった backup の path）を持ちうる。</summary>
        public Exception? Failure { get; }
        public bool IsSuccess => State == ContentUnitReleaseState.Released;
    }

    /// <summary>
    /// 単位に分けた revision を取得元へ出す入口。単位に分けた build、単位と索引の publish、版 2 の head の書き込みを、この順に 1 回の呼び出しで行う。
    /// host（menu、CI の batch、build の script）は「何を（request）、どこへ（取得元の root）」だけを渡し、段の順と失敗の規則はここが持つ。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 失敗の規則: head は最後の段で、同じ呼び出しで索引の公開まで終えた revision だけを指す。失敗した呼び出しは今の head を変えない
    /// （head の書き手が backup を戻せなかった時だけ head が無く、その path が <see cref="ContentUnitReleaseResult.Failure"/> の診断にある）。
    /// head の失敗で公開物を消さない（消すと、書き手が置き換えに成功した後の後片付けの失敗と区別できず、head が消えた revision を指しうる）。
    /// </para>
    /// <para>
    /// 段の例外は結果に入れて返す。外へ投げるのは呼び手の誤りだけ: 引数の検査と、build の段が投げる <see cref="ArgumentException"/>
    /// （coordinator の出力の root・contentSet の誤り）。log と Editor の UI は出さない（batch mode の CI から呼べるように。log は呼び手が結果から出す）。
    /// lock は持たない。同じ取得元の root への head の書き込みは、head の書き手と同じく後から書いた方が勝つ（head の書き手の競合の話に限る）。
    /// build の workspace は同じ artifacts root・contentSet の呼び出しで共有され、Full の build がその中身を消すので、
    /// 同じ workspace を使う呼び出しを並行させない（host が直列にする）。取得元の root と workspace の重なりの検査は正規化した path の字面だけで、別名は解決しない。
    /// </para>
    /// </remarks>
    public static class ContentUnitRelease
    {
        /// <param name="request">単位に分けた build の request（<see cref="BuildContentRequest.Units"/> を持ち、mode は <see cref="BuildContentMode.Full"/>）。</param>
        /// <param name="originRoot">取得元の root。単位は <c>&lt;root&gt;/&lt;単位の identity&gt;/</c>、索引は <c>&lt;root&gt;/&lt;revision&gt;/revision.json</c>、head はこの root の下の今の規則の path に置く。</param>
        public static ContentUnitReleaseResult Run(BuildContentRequest request, string originRoot) => Run(request, originRoot, Stages.Default);

        internal static ContentUnitReleaseResult Run(BuildContentRequest request, string originRoot, Stages stages)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (string.IsNullOrWhiteSpace(originRoot)) throw new ArgumentException("The origin root is required.", nameof(originRoot));
            if (stages == null) throw new ArgumentNullException(nameof(stages));

            // 受け付けの検査は build の段（Unity の build）を呼ぶ前に行い、拒む時は取得元の root に何も作らない。
            var rejections = Reject(request, originRoot);
            if (rejections.Count != 0)
                return new ContentUnitReleaseResult(ContentUnitReleaseState.Rejected, "The request cannot be released: " + string.Join(" ", rejections),
                    null, null, null, null);

            BuildContentResult build;
            try { build = stages.Build(request); }
            catch (ArgumentException) { throw; } // 呼び手の誤り（出力の root・contentSet）。今の coordinator の Build のまま外へ出す。
            catch (Exception ex)
            {
                return new ContentUnitReleaseResult(ContentUnitReleaseState.BuildFailed, "The build threw: " + ex.Message, null, null, null, ex);
            }
            if (!build.IsSuccess)
                return new ContentUnitReleaseResult(ContentUnitReleaseState.BuildFailed, "The build did not succeed: " + build.Summary, build, null, null, null);

            // publish と head の段は例外の型に依らず結果に入れる（ここでの ArgumentException は呼び手の誤りではなく段の失敗）。
            ContentUnitPublishResult published;
            try { published = stages.Publish(build, originRoot); }
            catch (Exception ex)
            {
                return new ContentUnitReleaseResult(ContentUnitReleaseState.PublishFailed, "The publish failed: " + ex.Message, build, null, null, ex);
            }

            // head の段へは、同じ呼び出しの publish の結果だけを渡す。失敗しても公開物を消さず、head を読み直して書き戻さない
            // （戻すのは書き手の契約で、ここで書き戻すと head の最終書き込みが変わり、読み手に head の無い瞬間を見せうる）。
            ContentOriginHeadWriteResult head;
            try { head = stages.Head(published); }
            catch (Exception ex)
            {
                return new ContentUnitReleaseResult(ContentUnitReleaseState.HeadFailed, "The origin head was not written: " + ex.Message, build, published,
                    null, ex);
            }
            return new ContentUnitReleaseResult(ContentUnitReleaseState.Released, "Released revision " + published.Revision + ".", build, published, head, null);
        }

        // publish できる条件のうち request から決まる物を、build の前に見る。条件は ContentPublishPolicy にあり、ここは文と、当たった物を全部返す形だけを持つ。
        // 渡すのは mode と除外の理由の名前だけで、候補の key は渡さない（key に理由の名前を含むだけの request を拒まない）。
        // build の後の report の検査（ContentPublishReports）は publish の段に残る。
        // 上書きは検査しない: 上書きの request は Units を持てない（Units は単位の constructor だけが入れる）ので、Units の検査に必ず当たる。
        // 各文は当たった条件の語（Units・Mode・Subset・OriginRoot）で始め、他の条件の語を含めない（test が語で当たった条件を見分ける）。
        private static List<string> Reject(BuildContentRequest request, string originRoot)
        {
            var rejections = new List<string>();
            if (request.Units == null)
                rejections.Add("Units: the request has no unit layout; only a build divided into units is released here.");
            if (ContentPublishPolicy.RejectMode(request.Mode.ToString()) != null)
                rejections.Add("Mode: only a Full build is published (the request is " + request.Mode + ").");
            if (ContentPublishPolicy.RejectSubset(request.Plan.ExcludedContent.Select(x => x.ReasonCode.ToString())) != null)
                rejections.Add("Subset: a plan narrowed to a selected subset is not published.");
            // Full の build は adapter を呼ぶ前に workspace（<ArtifactsRoot>/work の下）の中身を消す。取得元の root がその中にあると、
            // 次の Full の build が publish の段に入る前に前の公開物と head を消す。build が触る他の領域は呼び出しごとの新しい名前なので拒まない。
            // 比べるのは正規化した path の字面だけで、junction・symbolic link の別名は見ない。
            var workArea = Path.Combine(request.ArtifactsRoot, "work");
            if (BuildContentCoordinator.SamePath(workArea, originRoot) || BuildContentCoordinator.Contained(workArea, originRoot))
                rejections.Add("OriginRoot: the origin root must not be the build workspace area (<artifacts root>/work) or inside it.");
            return rejections;
        }

        /// <summary>3 つの段の関数。test は build を fake の adapter の coordinator に、失敗の経路では publish・head を差し替える。</summary>
        internal sealed class Stages
        {
            internal Stages(Func<BuildContentRequest, BuildContentResult> build, Func<BuildContentResult, string, ContentUnitPublishResult> publish,
                Func<ContentUnitPublishResult, ContentOriginHeadWriteResult> head)
            {
                Build = build ?? throw new ArgumentNullException(nameof(build));
                Publish = publish ?? throw new ArgumentNullException(nameof(publish));
                Head = head ?? throw new ArgumentNullException(nameof(head));
            }

            internal static Stages Default { get; } = new(request => new BuildContentCoordinator().Build(request),
                ContentTransportPublisher.PublishUnits, ContentOriginHeadWriter.WriteUnits);

            internal Func<BuildContentRequest, BuildContentResult> Build { get; }
            internal Func<BuildContentResult, string, ContentUnitPublishResult> Publish { get; }
            internal Func<ContentUnitPublishResult, ContentOriginHeadWriteResult> Head { get; }

            internal Stages WithBuild(Func<BuildContentRequest, BuildContentResult> build) => new(build, Publish, Head);
            internal Stages WithPublish(Func<BuildContentResult, string, ContentUnitPublishResult> publish) => new(Build, publish, Head);
            internal Stages WithHead(Func<ContentUnitPublishResult, ContentOriginHeadWriteResult> head) => new(Build, Publish, head);
        }
    }
}
