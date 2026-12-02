ev = {
    "E101": ["Coding Hackathon", 50],
    "E102": ["Robotics Workshop", 30],
    "E103": ["AI & Data Science Seminar", 100],
    "E104": ["UI/UX Design Sprint", 25]
}

st = {}

while True:
    print("\n1.Display  2.Register  3.Search  4.Cancel  5.Report  6.Common(E101 & E102)  7.Stats  8.Exit")
    c = input("Enter option: ")

    if c == "1":
        for i in ev:
            print(i, "-", ev[i][0], "(Cap:", ev[i][1], ")")

    elif c == "2":
        sid = input("Student ID: ")
        nm = input("Name: ")
        eid = input("Event ID: ").upper()

        if eid in ev:
            # check seat availability
            cnt = 0
            for k in st:
                if eid in st[k][1]:
                    cnt = cnt + 1
            if cnt < ev[eid][1]:
                if sid not in st:
                    st[sid] = [nm, set()]
                if eid not in st[sid][1]:
                    st[sid][1].add(eid)
                    print("Added.")
                else:
                    print("Already in this event.")
            else:
                print("No seats left.")
        else:
            print("Wrong event ID.")

    elif c == "3":
        sid = input("ID: ")
        if sid in st:
            print("Name: %s | Events: %s" % (st[sid][0], list(st[sid][1])))
        else:
            print("Not found.")

    elif c == "4":
        sid = input("Student ID: ")
        eid = input("Event ID: ").upper()
        if sid in st and eid in st[sid][1]:
            st[sid][1].remove(eid)
            print("Registration cancelled.")
        else:
            print("Record not found.")

    elif c == "5":
        for i in ev:
            cnt = 0
            for k in st:
                if i in st[k][1]:
                    cnt += 1
            print("%s (%s): %d registered, %d left" % (i, ev[i][0], cnt, ev[i][1] - cnt))

    elif c == "6":
        x = set()
        y = set()
        for k in st:
            if "E101" in st[k][1]:
                x.add(k)
            if "E102" in st[k][1]:
                y.add(k)
        both = x & y
        if len(both) > 0:
            for b in both:
                print(b + " - " + st[b][0])
        else:
            print("None")

    elif c == "7":
        tot = 0
        for k in st:
            tot = tot + len(st[k][1])
        print("Total students:", len(st), "| Total registrations:", tot)

    elif c == "8":
        break