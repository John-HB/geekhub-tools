using System;
using System.Collections.Generic;
using System.Windows.Forms;
using GeekHubTools;

internal static class Data
{
    public static List<RefItem> Load()
    {
        string raw =
        "数组\t数组\tO(1)\t按下标随机访问\t索引在有效范围内即可。\tvalue = A[i]\n" +
        "数组\t顺序查找\tO(n)\t无序或小型数组\t逐个比较；有序数组找到目标后可提前结束。\tfor i: if A[i]==x return i\n" +
        "数组\t二分查找\tO(log n)\t有序数组\t左右边界更新错误容易导致死循环。\tlo=0,hi=n-1; mid=(lo+hi)/2; 按大小缩小区间\n" +
        "数组\t动态数组\t均摊 O(1)\t末尾追加频繁\t扩容复制会使单次最坏 O(n)。\tif size==capacity: resize(2*capacity); A[size++]=x\n" +
        "数组\t双指针\tO(n)\t有序数组、链表、区间问题\t指针移动条件需证明不会遗漏答案。\tl=0,r=n-1; 根据条件移动 l 或 r\n" +
        "数组\t滑动窗口\tO(n)\t连续子数组或子串\t窗口扩张与收缩保持问题性质。\tfor r: add A[r]; while 不满足: remove A[l++]\n" +
        "数组\t前缀和\tO(1) 查询\t多次静态区间求和\t只适用于元素不频繁修改的区间和。\tS[0]=0; S[i+1]=S[i]+A[i]; sum(l,r)=S[r+1]-S[l]\n" +
        "数组\t差分数组\tO(1) 修改\t多次区间增加\t区间修改后一次前缀和还原。\td[l]+=v; d[r+1]-=v; 求前缀和\n" +
        "链表\t单链表\tO(n) 查找\t插入删除 O(1)\t操作前需保存前后节点，防止断链。\tnode.next = newNode; newNode.next = next\n" +
        "链表\t双链表\tO(n) 查找\t双向遍历、已知节点删除\t维护 prev 和 next 两个指针。\tp.prev.next=p.next; p.next.prev=p.prev\n" +
        "链表\t快慢指针\tO(n)\t环检测、找中点\t快指针每次两步，慢指针每次一步。\tslow=slow.next; fast=fast.next.next\n" +
        "链表\t合并有序链表\tO(m+n)\t归并两个有序序列\t剩余节点可直接整段接上。\t选较小头节点，递归或迭代连接\n" +
        "链表\t虚拟头结点\tO(n)\t头插、删除头节点\t减少边界分支。\tdummy.next=head; 在 dummy 后统一操作\n" +
        "栈\t栈\tO(1)\t后进先出操作\t注意空栈弹出和下溢。\tpush(x); x=pop()\n" +
        "栈\t括号匹配\tO(n)\t括号序列合法性\t右括号时检查栈顶是否匹配。\t左括号入栈；右括号与栈顶配对，否则失败\n" +
        "栈\t单调栈\tO(n)\t下一个更大或更小元素\t每个元素通常入栈出栈各一次。\t维护递增或递减栈，弹出时计算答案\n" +
        "栈\t中缀转后缀\tO(n)\t表达式求值\t运算符优先级和结合性要一致。\t操作数直接输出；运算符按优先级入栈\n" +
        "栈\t递归调用栈\tO(depth)\t深度优先过程\t递归过深可能栈溢出。\t每次调用保存返回地址和局部状态\n" +
        "队列\t队列\tO(1)\t先进先出操作\t循环队列需处理队满与队空。\trear 入队；front 出队\n" +
        "队列\t循环队列\tO(1)\t固定容量缓冲\t区分容量 n 与 n-1 的判满约定。\t(front==(rear+1)%capacity) 可表示满\n" +
        "队列\t双端队列\tO(1)\t两端插入删除\t根据问题选择从左或右操作。\tpush_back/pop_front 等\n" +
        "队列\tBFS 队列\tO(V+E)\t无权图最短路、层序遍历\t首次入队即标记访问，避免重复。\t起点入队；出队扩展邻居并入队\n" +
        "树\t二叉树\tO(n)\t层次化数据\t递归遍历需处理空节点。\tif root==null: return\n" +
        "树\t中序遍历\tO(n)\t二叉搜索树有序输出\t左—根—右。\tpreorder(left); visit(root); preorder(right)\n" +
        "树\t层序遍历\tO(n)\t逐层处理节点\t记录当前层大小可分层。\t根入队；出队并把左右孩子入队\n" +
        "树\t完全二叉树\tO(log n) 定位\t堆和数组存储\t从 1 编号时孩子为 2i、2i+1。\tparent=i/2; children=2i,2i+1\n" +
        "树\tAVL 树\tO(log n)\t需要严格平衡的搜索\t插入删除后旋转维护平衡因子。\t失衡时按 LL/LR/RR/RL 旋转\n" +
        "树\t堆\tO(log n) 调整\t优先队列、Top K\t最大堆根为最大元素。\t插入后上浮；删除根后下沉\n" +
        "树\t字典树 Trie\tO(L)\t字符串前缀查询\t节点数量多时注意内存占用。\t沿字符建边，结束节点标记单词\n" +
        "图\t图\tO(V+E)\t网络、依赖关系\t区分有向无向、是否有权。\t邻接表保存每个顶点的邻居\n" +
        "图\tBFS\tO(V+E)\t无权最短路\t队列先进先出保证层序扩展。\t访问起点并入队；逐层扩展邻居\n" +
        "图\t拓扑排序\tO(V+E)\t有向无环图依赖排序\t存在环时无拓扑序。\t入度为0入队，删除边后新零入度入队\n" +
        "图\tDijkstra\tO((V+E)logV)\t非负权单源最短路\t不能可靠处理负权边。\t优先队列取最小距离，松弛邻边\n" +
        "图\tFloyd\tO(V³)\t多源全源最短路\t空间通常 O(V²)，适合稠密小图。\tfor k,i,j: d[i][j]=min(d[i][j],d[i][k]+d[k][j])\n" +
        "图\tKruskal\tO(ElogE)\t稀疏图最小生成树\t并查集判断是否形成环。\t按权重排序，依次合并不同集合的边\n" +
        "图\tPrim\tO(ElogV)\t稠密图最小生成树\t维护到已选集合的最小边。\t每次选最小跨边并把新点加入\n" +
        "排序\t冒泡排序\tO(n²)\t教学与小规模数据\t每一轮确定一个最大或最小元素。\t相邻比较交换，重复 n-1 轮\n" +
        "排序\t选择排序\tO(n²)\t交换次数少\t不稳定，不适合大规模数据。\t每轮选最小元素放到前面\n" +
        "排序\t希尔排序\t约 O(n^1.3)\t中等规模数组\t性能依赖增量序列，不稳定。\t按间隔分组插入排序，逐步缩小间隔\n" +
        "排序\t归并排序\tO(nlogn)\t稳定排序、外部排序\t合并需 O(n) 额外空间。\t递归拆分；有序合并两半\n" +
        "排序\t快速排序\t平均 O(nlogn)\t内存受限的通用排序\t最坏 O(n²)，需合理选择基准。\t分区后递归处理左右两部分\n" +
        "排序\t计数排序\tO(n+k)\t小范围整数\tk 为值域，值域过大时不实用。\t统计频次，按前缀确定位置\n" +
        "排序\t桶排序\t平均 O(n+k)\t数据均匀分布\t桶内排序和桶数量影响性能。\t按映射分桶，桶内排序后依次合并\n" +
        "查找\t哈希表\t平均 O(1)\t快速键值查找\t需处理冲突，最坏可能 O(n)。\th=hash(key)%capacity; 在冲突链中查找\n" +
        "查找\t拉链法\t平均 O(1)\t哈希冲突处理\t链表过长会退化。\t每个桶保存链表或树结构\n" +
        "查找\t开放寻址\t平均 O(1)\t缓存友好的哈希表\t负载因子过高会降低性能。\t冲突后按线性或二次探测找空位\n" +
        "查找\t跳表\t期望 O(log n)\t有序键值结构\t依赖随机层级，实现较复杂。\t多层索引稀疏前进，底层精确查找\n" +
        "查找\tB 树\tO(log n)\t磁盘和数据库索引\t节点多分支，减少磁盘 I/O。\t按关键字区间选择子树并查找\n" +
        "查找\tB+ 树\tO(log n)\t数据库范围查询\t数据集中在叶子并形成链表。\t内部节点导航，叶子顺序链接\n" +
        "查找\t斐波那契查找\tO(log n)\t有序顺序表\t利用黄金分割选择探测位置，减少平均比较次数。\t仍要求表有序，实际收益依赖实现成本。\n";
        List<RefItem> result = new List<RefItem>();
        foreach (string line in raw.Split('\n'))
        {
            string[] p = line.Split('\t');
            if (p.Length < 4) continue;
            result.Add(new RefItem(p[0], p[1], p[2], p[3]));
        }
        return result;
    }
}

internal sealed class MainForm : ReferenceForm
{
    public MainForm() : base("数据结构算法速查", "数据结构算法速查", "数组 / 链表 / 栈队列 / 树图 / 排序查找", Data.Load()) { try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { } UiSkin.Skin(this); }
}
